using Moq;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ArtemisBankLogic.Features.Loans.Commands;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using Application.Interfaces.Services;
using Application.DTOs;
using Core.Application.Interfaces.Identity;
using ArtemisBankLogic.DTOs.General;
using Core.Application.DTOs.User;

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
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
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
            _mockUserQueriesService = new Mock<IUserQueriesService>();

            _handler = new CreateLoanCommandHandler(
                _mockLoanReadRepo.Object,
                _mockLoanWriteRepo.Object,
                _mockSavingsReadRepo.Object,
                _mockSavingsWriteRepo.Object,
                _mockCreditCardReadRepo.Object,
                _mockTransactionWriteRepo.Object,
                _mockEmailService.Object,
                _mockUserQueriesService.Object
            );
        }

        // PRUEBA 1: CAMINO FELIZ (Todo válido y sin alto riesgo)
        [Fact]
        public async Task Handle_ShouldCreateLoan_WhenAllDataIsValidAndRiskIsLow()
        {
            // --- ARRANGE ---
            var clientId = Guid.NewGuid();
            var otherClientId = Guid.NewGuid();

            var command = new CreateLoanCommand
            {
                ClientId = clientId,
                CapitalAmount = 10000,
                TermInMonths = 12,
                AnnualInterestRate = 12,
                ConfirmHighRisk = false,
                AdminUserId = Guid.NewGuid().ToString()
            };

            // Simulamos cuentas para 2 clientes
            var accounts = new List<SavingsAccount>
            {
                new SavingsAccount { Id = Guid.NewGuid(), ClientId = clientId, Type = "Principal", Status = "Activa", AccountNumber = "123456" },
                new SavingsAccount { Id = Guid.NewGuid(), ClientId = otherClientId, Type = "Principal", Status = "Activa", AccountNumber = "789012" }
            };

            // CORRECCIÓN: Compatibilidad total con firmas que reciben expresiones y filtros opcionales
            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(accounts);

            var otherLoan = new Loan { ClientId = otherClientId, Status = "Activo", PendingAmount = 100000, LoanNumber = "9999" };
            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Loan> { otherLoan });

            _mockCreditCardReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<CreditCard>());

            // CORRECCIÓN DEL NULL: Agregamos la simulación del servicio de Identity
            var dummyUser = new UserReadDto(clientId, "juanp", "Juan", "Perez", "001", "j@test.com", "Cliente", true, DateTime.UtcNow);
            var userResponse = new ResponseDto<UserReadDto> { HasError = false, Data = dummyUser };
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(userResponse);

            // --- ACT ---
            var response = await _handler.Handle(command, CancellationToken.None);

            // --- ASSERT ---
            Assert.False(response.HasError);
            Assert.False(response.IsHighRiskConflict);
            Assert.NotNull(response.LoanData);

            _mockLoanWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Loan>()), Times.Once);
            _mockTransactionWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Transaction>()), Times.Once);
        }

        // PRUEBA 2: REGLA DE NEGOCIO (Ya tiene un préstamo activo)
        [Fact]
        public async Task Handle_ShouldReturnError_WhenClientAlreadyHasActiveLoan()
        {
            // --- ARRANGE ---
            var clientId = Guid.NewGuid();
            var command = new CreateLoanCommand { ClientId = clientId, TermInMonths = 12 };

            var activeLoan = new Loan { ClientId = clientId, Status = "Activo" };

            // CORRECCIÓN: Mantenemos el filtro flexible con It.IsAny
            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Loan> { activeLoan });

            // --- ACT ---
            var response = await _handler.Handle(command, CancellationToken.None);

            // --- ASSERT ---
            Assert.True(response.HasError);
            Assert.Equal("Este cliente ya tiene un préstamo activo asignado.", response.Error);

            _mockLoanWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Loan>()), Times.Never);
        }

        // PRUEBA 3: ALTO RIESGO (Deuda supera el promedio del sistema)
        [Fact]
        public async Task Handle_ShouldReturnHighRiskConflict_WhenProjectedDebtExceedsAverageAndNotConfirmed()
        {
            // --- ARRANGE ---
            var clientId = Guid.NewGuid();
            var otherClientId = Guid.NewGuid();

            var command = new CreateLoanCommand
            {
                ClientId = clientId,
                CapitalAmount = 1000000,
                TermInMonths = 60,
                AnnualInterestRate = 18,
                ConfirmHighRisk = false
            };

            var accounts = new List<SavingsAccount>
            {
                new SavingsAccount { ClientId = clientId, Type = "Principal", Status = "Activa" },
                new SavingsAccount { ClientId = otherClientId, Type = "Principal", Status = "Activa" }
            };

            // CORRECCIÓN: Mantenemos el filtro flexible con It.IsAny
            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(accounts);

            var otherClientLoan = new Loan { ClientId = otherClientId, Status = "Activo", PendingAmount = 10000 };
            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Loan> { otherClientLoan });

            _mockCreditCardReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<CreditCard>());

            // --- ACT ---
            var response = await _handler.Handle(command, CancellationToken.None);

            // --- ASSERT ---
            Assert.True(response.HasError);
            Assert.True(response.IsHighRiskConflict);
            Assert.NotNull(response.RiskData);

            _mockLoanWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Loan>()), Times.Never);
        }
    }
}
