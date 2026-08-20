using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.Services.Admin;
using ArtemisBankLogic.ViewModels.LoanVM;
using Core.Application.DTOs.User;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Xunit;

namespace ArtemisBank.Tests.Services.Admin
{
    public class LoanServiceTests
    {
        private readonly Mock<IGenericReadRepository<Loan>> _mockLoanReadRepo;
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockSavingsReadRepo;
        private readonly Mock<IGenericReadRepository<CreditCard>> _mockCreditCardReadRepo;
        private readonly Mock<IGenericReadRepository<AmortizationQuota>> _mockQuotaReadRepo;
        private readonly Mock<IGenericWriteRepository<AmortizationQuota>> _mockQuotaWriteRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<IEmailService> _mockEmailService;
        private readonly Mock<ITransactionProcessingService> _mockTransactionProcessor;
        private readonly Mock<ILogger<LoanService>> _mockLogger;

        private readonly LoanService _service;

        public LoanServiceTests()
        {
            _mockLoanReadRepo = new Mock<IGenericReadRepository<Loan>>();
            _mockSavingsReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockCreditCardReadRepo = new Mock<IGenericReadRepository<CreditCard>>();
            _mockQuotaReadRepo = new Mock<IGenericReadRepository<AmortizationQuota>>();
            _mockQuotaWriteRepo = new Mock<IGenericWriteRepository<AmortizationQuota>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockEmailService = new Mock<IEmailService>();
            _mockTransactionProcessor = new Mock<ITransactionProcessingService>();
            _mockLogger = new Mock<ILogger<LoanService>>();

            // CORRECCIÓN: Firma exacta de 8 argumentos del constructor real de LoanService
            _service = new LoanService(
                _mockLoanReadRepo.Object,
                _mockSavingsReadRepo.Object,
                _mockCreditCardReadRepo.Object,
                _mockQuotaReadRepo.Object,
                _mockQuotaWriteRepo.Object,
                _mockUserQueriesService.Object,
                _mockEmailService.Object,
                _mockTransactionProcessor.Object,
                _mockLogger.Object
            );
        }

        [Fact]
        public async Task AssignLoanAsync_ShouldReturnError_WhenClientNotFoundOrInactive()
        {
            var vm = new LoanSaveViewModel { ClientId = Guid.NewGuid(), CapitalAmount = 50000m, TermInMonths = 12, AnnualInterestRate = 12m };

            _mockUserQueriesService.Setup(s => s.GetByIdAsync(vm.ClientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = true, Data = null });

            var result = await _service.AssignLoanAsync(vm, "admin");

            Assert.True(result.HasError);
            Assert.Equal("El cliente seleccionado no existe o no se encuentra activo.", result.Error);
        }

        [Fact]
        public async Task AssignLoanAsync_ShouldReturnError_WhenClientHasNoActiveMainAccount()
        {
            var clientId = Guid.NewGuid();
            var vm = new LoanSaveViewModel { ClientId = clientId, CapitalAmount = 50000m, TermInMonths = 12, AnnualInterestRate = 12m };

            var clientDto = new UserReadDto(clientId, "juanp", "Juan", "Pérez", "001", "juan@test.com", "Cliente", true, DateTime.UtcNow);
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = clientDto });

            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Loan>());

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount>());

            var result = await _service.AssignLoanAsync(vm, "admin");

            Assert.True(result.HasError);
            Assert.Contains("cuenta de ahorro principal activa", result.Error);
        }

        [Fact]
        public async Task AssignLoanAsync_ShouldCreateLoanAndDisburse_WhenValid()
        {
            var clientId = Guid.NewGuid();
            var vm = new LoanSaveViewModel { ClientId = clientId, CapitalAmount = 50000m, TermInMonths = 12, AnnualInterestRate = 12m, ConfirmHighRisk = true };

            var clientDto = new UserReadDto(clientId, "juanp", "Juan", "Pérez", "001", "juan@test.com", "Cliente", true, DateTime.UtcNow);
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = clientDto });

            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Loan>());

            var mainAccount = new SavingsAccount { Id = Guid.NewGuid(), ClientId = clientId, Type = "Principal", Status = "Activa", Balance = 5000m, AccountNumber = "123456789" };
            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { mainAccount });

            _mockCreditCardReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<CreditCard>());

            var result = await _service.AssignLoanAsync(vm, "admin");

            Assert.False(result.HasError);

            // CORRECCIÓN: Verificaciones mediante el TransactionProcessor
            _mockTransactionProcessor.Verify(p => p.CreateLoanAsync(It.IsAny<Loan>()), Times.Once);
            _mockTransactionProcessor.Verify(p => p.UpdateSavingsAccountBalanceAsync(mainAccount.Id, vm.CapitalAmount, true), Times.Once);
            _mockTransactionProcessor.Verify(p => p.CreateTransactionAsync(It.IsAny<Transaction>()), Times.Once);
        }

        [Fact]
        public async Task UpdateInterestRateAsync_ShouldRecalculateFutureQuotas_WhenValid()
        {
            var loanId = Guid.NewGuid();
            var quotaId = Guid.NewGuid();
            var loan = new Loan
            {
                Id = loanId,
                Status = "Activo",
                ClientId = Guid.NewGuid(),
                LoanNumber = "123456789",
                AnnualInterestRate = 12m,
                PendingAmount = 10000m,
                AmortizationQuotas = new List<AmortizationQuota>
                {
                    new AmortizationQuota { Id = quotaId, LoanId = loanId, PaymentStatus = "Pendiente", DueDate = DateTime.Today.AddMonths(1), CapitalAmount = 5000m, InstallmentAmount = 5500m, InstallmentNumber = 1 }
                }
            };

            // Mock del método que busca con la expresión para incluir AmortizationQuotas
            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Loan> { loan });

            var clientDto = new UserReadDto(loan.ClientId, "juanp", "Juan", "Pérez", "001", "juan@test.com", "Cliente", true, DateTime.UtcNow);
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(loan.ClientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = clientDto });

            var result = await _service.UpdateInterestRateAsync(loanId, 15m);

            Assert.False(result.HasError);

            // CORRECCIÓN: Verificaciones mediante el TransactionProcessor
            _mockTransactionProcessor.Verify(p => p.UpdateAmortizationQuotaAsync(quotaId, It.IsAny<Action<AmortizationQuota>>()), Times.Once);
            _mockTransactionProcessor.Verify(p => p.UpdateLoanInterestRateAsync(loanId, 15m, It.IsAny<decimal>()), Times.Once);
        }
    }
}
