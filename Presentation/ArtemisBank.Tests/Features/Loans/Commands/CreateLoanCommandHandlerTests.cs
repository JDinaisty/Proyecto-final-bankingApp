using Xunit;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using ArtemisBankLogic.Features.Loans.Commands;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using Application.Interfaces.Services;
using Application.DTOs;

namespace ArtemisBank.Tests.Features.Loans.Commands
{
    public class CreateLoanCommandHandlerTests
    {
        private readonly Mock<IGenericReadRepository<Loan>> _mockLoanReadRepo;
        private readonly Mock<IGenericWriteRepository<Loan>> _mockLoanWriteRepo;
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockSavingsReadRepo;
        private readonly Mock<IGenericWriteRepository<SavingsAccount>> _mockSavingsWriteRepo;
        private readonly Mock<IGenericReadRepository<CreditCard>> _mockCreditCardReadRepo;
        private readonly Mock<IGenericWriteRepository<Transaction>> _mockTransactionWriteRepo;
        private readonly Mock<IEmailService> _mockEmailService;
        private readonly CreateLoanCommandHandler _handler;

        public CreateLoanCommandHandlerTests()
        {
            _mockLoanReadRepo = new Mock<IGenericReadRepository<Loan>>();
            _mockLoanWriteRepo = new Mock<IGenericWriteRepository<Loan>>();
            _mockSavingsReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockSavingsWriteRepo = new Mock<IGenericWriteRepository<SavingsAccount>>();
            _mockCreditCardReadRepo = new Mock<IGenericReadRepository<CreditCard>>();
            _mockTransactionWriteRepo = new Mock<IGenericWriteRepository<Transaction>>();
            _mockEmailService = new Mock<IEmailService>();

            _handler = new CreateLoanCommandHandler(
                _mockLoanReadRepo.Object,
                _mockLoanWriteRepo.Object,
                _mockSavingsReadRepo.Object,
                _mockSavingsWriteRepo.Object,
                _mockCreditCardReadRepo.Object,
                _mockTransactionWriteRepo.Object,
                _mockEmailService.Object
            );
        }

        // PRUEBA 1: CAMINO FELIZ (Todo válido y sin alto riesgo)
        [Fact]
        public async Task Handle_ShouldCreateLoan_WhenAllDataIsValidAndRiskIsLow()
        {
            // --- ARRANGE ---
            var clientId = Guid.NewGuid();
            var otherClientId = Guid.NewGuid(); // Cliente extra para subir el promedio del banco

            var command = new CreateLoanCommand
            {
                ClientId = clientId,
                CapitalAmount = 10000,
                TermInMonths = 12,
                AnnualInterestRate = 12,
                ConfirmHighRisk = false
            };

            // Simulamos cuentas para 2 clientes
            var accounts = new List<SavingsAccount>
            {
                new SavingsAccount { ClientId = clientId, Type = "Principal", Status = "Activa" },
                new SavingsAccount { ClientId = otherClientId, Type = "Principal", Status = "Activa" }
            };
            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(accounts);

            // Simulamos que el OTRO cliente tiene un préstamo grande (100,000)
            // Así el promedio del sistema es 50,000. Nuestro préstamo de 10,000 pasará como Riesgo Bajo.
            var otherLoan = new Loan { ClientId = otherClientId, Status = "Activo", PendingAmount = 100000 };
            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Loan> { otherLoan });

            _mockCreditCardReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<CreditCard>());

            // --- ACT ---
            var response = await _handler.Handle(command, CancellationToken.None);

            // --- ASSERT ---
            Assert.False(response.HasError); // Ya no debe dar error
            Assert.False(response.IsHighRiskConflict);

            // Verificamos que se creó el préstamo, la transacción y se envió el correo
            _mockLoanWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Loan>()), Times.Once);
            _mockTransactionWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Transaction>()), Times.Once);
            _mockEmailService.Verify(e => e.SendAsync(It.IsAny<EmailRequestDto>()), Times.Once);
        }

        // PRUEBA 2: REGLA DE NEGOCIO (Ya tiene un préstamo activo)
        [Fact]
        public async Task Handle_ShouldReturnError_WhenClientAlreadyHasActiveLoan()
        {
            // --- ARRANGE ---
            var clientId = Guid.NewGuid();
            var command = new CreateLoanCommand { ClientId = clientId, TermInMonths = 12 };

            // Simulamos que el cliente YA TIENE un préstamo activo
            var activeLoan = new Loan { ClientId = clientId, Status = "Activo" };
            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Loan> { activeLoan });

            // --- ACT ---
            var response = await _handler.Handle(command, CancellationToken.None);

            // --- ASSERT ---
            Assert.True(response.HasError);
            Assert.Equal("Este cliente ya tiene un préstamo activo asignado.", response.Error);

            // Verificamos que NO se intentó guardar nada
            _mockLoanWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Loan>()), Times.Never);
        }

        // PRUEBA 3: ALTO RIESGO (Deuda supera el promedio del sistema)
        [Fact]
        public async Task Handle_ShouldReturnHighRiskConflict_WhenProjectedDebtExceedsAverageAndNotConfirmed()
        {
            // --- ARRANGE ---
            var clientId = Guid.NewGuid();
            var otherClientId = Guid.NewGuid(); // Otro cliente para calcular promedios

            var command = new CreateLoanCommand
            {
                ClientId = clientId,
                CapitalAmount = 1000000, // Un millón (monto muy alto para disparar el riesgo)
                TermInMonths = 60,
                AnnualInterestRate = 18,
                ConfirmHighRisk = false // No lo confirmamos para que explote
            };

            // Simulamos cuentas para 2 clientes (para que el promedio se divida entre 2)
            var accounts = new List<SavingsAccount>
            {
                new SavingsAccount { ClientId = clientId, Type = "Principal", Status = "Activa" },
                new SavingsAccount { ClientId = otherClientId, Type = "Principal", Status = "Activa" }
            };
            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(accounts);

            // Simulamos que el otro cliente tiene una deuda bajita (10,000)
            var otherClientLoan = new Loan { ClientId = otherClientId, Status = "Activo", PendingAmount = 10000 };
            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Loan> { otherClientLoan });

            _mockCreditCardReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<CreditCard>());

            // --- ACT ---
            var response = await _handler.Handle(command, CancellationToken.None);

            // --- ASSERT ---
            Assert.True(response.HasError);
            Assert.True(response.IsHighRiskConflict); // Debe saltar la alerta de Alto Riesgo
            Assert.NotNull(response.RiskData); // Debe traer la data del riesgo (CurrentDebt, Projected, etc.)

            // Verificamos que NO se guardó el préstamo por seguridad
            _mockLoanWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Loan>()), Times.Never);
        }
    }
}