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
using Core.Application.Interfaces.Identity;
using ArtemisBankLogic.DTOs.General;
using Core.Application.DTOs.User;
using Application.DTOs;

namespace ArtemisBank.Tests.Features.Loans.Commands
{
    public class UpdateLoanRateCommandHandlerTests
    {
        private readonly Mock<IGenericReadRepository<Loan>> _mockLoanReadRepo;
        private readonly Mock<IGenericWriteRepository<Loan>> _mockLoanWriteRepo;
        private readonly Mock<IGenericWriteRepository<AmortizationQuota>> _mockQuotaWriteRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<IEmailService> _mockEmailService;
        private readonly UpdateLoanRateCommandHandler _handler;

        public UpdateLoanRateCommandHandlerTests()
        {
            _mockLoanReadRepo = new Mock<IGenericReadRepository<Loan>>();
            _mockLoanWriteRepo = new Mock<IGenericWriteRepository<Loan>>();
            _mockQuotaWriteRepo = new Mock<IGenericWriteRepository<AmortizationQuota>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockEmailService = new Mock<IEmailService>();

            _handler = new UpdateLoanRateCommandHandler(
                _mockLoanReadRepo.Object,
                _mockLoanWriteRepo.Object,
                _mockQuotaWriteRepo.Object,
                _mockUserQueriesService.Object,
                _mockEmailService.Object
            );
        }

        [Fact]
        public async Task Handle_ShouldUpdateRateAndRecalculateFutureQuotas_WhenDataIsValid()
        {
            // --- ARRANGE ---
            var loanId = Guid.NewGuid();
            var clientId = Guid.NewGuid();
            var command = new UpdateLoanRateCommand
            {
                Id = loanId.ToString(),
                AnnualInterestRate = 14.0m
            };

            // Creamos un préstamo activo con una cuota futura pendiente válida para recálculo
            var loan = new Loan
            {
                Id = loanId,
                ClientId = clientId,
                LoanNumber = "123456789",
                Status = "Activo",
                AnnualInterestRate = 12.0m,
                AmortizationQuotas = new List<AmortizationQuota>
                {
                    new AmortizationQuota
                    {
                        Id = Guid.NewGuid(),
                        InstallmentNumber = 1,
                        DueDate = DateTime.UtcNow.AddMonths(1), // Futura
                        InstallmentAmount = 5000,
                        PendingInstallmentAmount = 5000,
                        CapitalAmount = 4000,
                        InterestAmount = 1000,
                        PaymentStatus = "Pendiente",
                        IsLate = false
                    }
                }
            };

            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Loan> { loan });

            // Simulamos el servicio de usuario para el envío del correo
            var dummyUser = new UserReadDto(clientId, "juanp", "Juan", "Pérez", "00100000000", "juan@test.com", "Cliente", true, DateTime.UtcNow);
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = dummyUser });

            // --- ACT ---
            var response = await _handler.Handle(command, CancellationToken.None);

            // --- ASSERT ---
            Assert.False(response.HasError);

            // Verificamos que se actualizó la cuota futura
            _mockQuotaWriteRepo.Verify(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Action<AmortizationQuota>>()), Times.Once);

            // Verificamos que se actualizó la tasa y la deuda total en el préstamo
            _mockLoanWriteRepo.Verify(r => r.UpdateAsync(loanId, It.IsAny<Action<Loan>>()), Times.Once);

            // Verificamos que se envió la notificación por correo al cliente
            _mockEmailService.Verify(e => e.SendAsync(It.IsAny<EmailRequestDto>()), Times.Once);
        }

        [Fact]
        public async Task Handle_ShouldReturnError_WhenLoanIsNotActive()
        {
            // --- ARRANGE ---
            var loanId = Guid.NewGuid();
            var command = new UpdateLoanRateCommand { Id = loanId.ToString(), AnnualInterestRate = 10.0m };

            // Préstamo en estado completado o inactivo
            var loan = new Loan { Id = loanId, Status = "Completado" };
            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Loan> { loan });

            // --- ACT ---
            var response = await _handler.Handle(command, CancellationToken.None);

            // --- ASSERT ---
            Assert.True(response.HasError);
            Assert.Equal("Solo se puede modificar la tasa de interés de préstamos activos.", response.Error);
        }

        [Fact]
        public async Task Handle_ShouldReturnError_WhenNoFutureQuotasAvailable()
        {
            // --- ARRANGE ---
            var loanId = Guid.NewGuid();
            var command = new UpdateLoanRateCommand { Id = loanId.ToString(), AnnualInterestRate = 10.0m };

            // Préstamo sin cuotas futuras válidas (ej. cuota con fecha pasada o ya pagada)
            var loan = new Loan
            {
                Id = loanId,
                Status = "Activo",
                AmortizationQuotas = new List<AmortizationQuota>
                {
                    new AmortizationQuota
                    {
                        DueDate = DateTime.UtcNow.AddMonths(-1), // Pasada
                        PaymentStatus = "Pagada"
                    }
                }
            };

            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Loan> { loan });

            // --- ACT ---
            var response = await _handler.Handle(command, CancellationToken.None);

            // --- ASSERT ---
            Assert.True(response.HasError);
            Assert.Equal("No existen cuotas futuras pendientes para recalcular.", response.Error);
        }
    }
}