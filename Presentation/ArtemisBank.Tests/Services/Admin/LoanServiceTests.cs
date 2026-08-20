using Xunit;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using ArtemisBankLogic.Services.Admin;
using ArtemisBankLogic.ViewModels.LoanVM;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using Core.Application.Interfaces.Identity;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using Core.Application.DTOs.User;
using Application.DTOs;

namespace ArtemisBank.Tests.Services.Admin
{
    public class LoanServiceTests
    {
        private readonly Mock<IGenericWriteRepository<Loan>> _mockLoanWriteRepo;
        private readonly Mock<IGenericReadRepository<Loan>> _mockLoanReadRepo;
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockSavingsReadRepo;
        private readonly Mock<IGenericWriteRepository<SavingsAccount>> _mockSavingsWriteRepo;
        private readonly Mock<IGenericWriteRepository<Transaction>> _mockTransactionWriteRepo;
        private readonly Mock<IGenericReadRepository<CreditCard>> _mockCreditCardReadRepo;
        private readonly Mock<IGenericReadRepository<AmortizationQuota>> _mockQuotaReadRepo;
        private readonly Mock<IGenericWriteRepository<AmortizationQuota>> _mockQuotaWriteRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<IEmailService> _mockEmailService;

        private readonly LoanService _service;

        public LoanServiceTests()
        {
            _mockLoanWriteRepo = new Mock<IGenericWriteRepository<Loan>>();
            _mockLoanReadRepo = new Mock<IGenericReadRepository<Loan>>();
            _mockSavingsReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockSavingsWriteRepo = new Mock<IGenericWriteRepository<SavingsAccount>>();
            _mockTransactionWriteRepo = new Mock<IGenericWriteRepository<Transaction>>();
            _mockCreditCardReadRepo = new Mock<IGenericReadRepository<CreditCard>>();
            _mockQuotaReadRepo = new Mock<IGenericReadRepository<AmortizationQuota>>();
            _mockQuotaWriteRepo = new Mock<IGenericWriteRepository<AmortizationQuota>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockEmailService = new Mock<IEmailService>();

            _service = new LoanService(
                _mockLoanWriteRepo.Object,
                _mockLoanReadRepo.Object,
                _mockSavingsReadRepo.Object,
                _mockSavingsWriteRepo.Object,
                _mockTransactionWriteRepo.Object,
                _mockCreditCardReadRepo.Object,
                _mockQuotaReadRepo.Object,
                _mockQuotaWriteRepo.Object,
                _mockUserQueriesService.Object,
                _mockEmailService.Object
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
            _mockLoanWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Loan>()), Times.Once);
            _mockSavingsWriteRepo.Verify(r => r.UpdateAsync(mainAccount.Id, It.IsAny<Action<SavingsAccount>>()), Times.Once);
            _mockTransactionWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Transaction>()), Times.Once);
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
                PendingAmount = 10000m
            };

            var quotas = new List<AmortizationQuota>
            {
                new AmortizationQuota { Id = quotaId, LoanId = loanId, PaymentStatus = "Pendiente", DueDate = DateTime.Today.AddMonths(1), CapitalAmount = 5000m, InstallmentAmount = 5500m }
            };

            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Loan> { loan });

            _mockQuotaReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<AmortizationQuota, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(quotas);

            var clientDto = new UserReadDto(loan.ClientId, "juanp", "Juan", "Pérez", "001", "juan@test.com", "Cliente", true, DateTime.UtcNow);
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(loan.ClientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = clientDto });

            var result = await _service.UpdateInterestRateAsync(loanId, 15m);

            Assert.False(result.HasError);
            _mockQuotaWriteRepo.Verify(r => r.UpdateAsync(quotaId, It.IsAny<Action<AmortizationQuota>>()), Times.Once);
            _mockLoanWriteRepo.Verify(r => r.UpdateAsync(loanId, It.IsAny<Action<Loan>>()), Times.Once);
        }
    }
}