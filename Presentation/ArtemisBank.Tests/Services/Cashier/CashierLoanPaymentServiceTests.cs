using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.Services;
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

namespace ArtemisBank.Tests.Services.Cashier
{
    public class CashierLoanPaymentServiceTests
    {
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockSavingsReadRepo;
        private readonly Mock<IGenericReadRepository<Loan>> _mockLoanReadRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<IEmailService> _mockEmailService;
        private readonly Mock<ITransactionProcessingService> _mockTransactionProcessor;
        private readonly CashierLoanPaymentService _service;
        private readonly Mock<ILogger<CashierLoanPaymentService>> _mockLogger;

        public CashierLoanPaymentServiceTests()
        {
            _mockSavingsReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockLoanReadRepo = new Mock<IGenericReadRepository<Loan>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockEmailService = new Mock<IEmailService>();
            _mockTransactionProcessor = new Mock<ITransactionProcessingService>();
            _mockLogger = new Mock<ILogger<CashierLoanPaymentService>>();

            _service = new CashierLoanPaymentService(
                _mockSavingsReadRepo.Object,
                _mockLoanReadRepo.Object,
                _mockUserQueriesService.Object,
                _mockEmailService.Object,
                _mockTransactionProcessor.Object,
                _mockLogger.Object
            );
        }

        [Fact]
        public async Task ValidateLoanPaymentAsync_ShouldCalculateEffectiveAmount_WhenPayingMoreThanPendingDebt()
        {
            var vm = new CashierLoanPaymentViewModel { Amount = 1500, SourceAccountNumber = "111", LoanNumber = "222" };

            var account = new SavingsAccount { AccountNumber = "111", Status = "Activa", Balance = 5000, ClientId = Guid.NewGuid() };
            var loan = new Loan { LoanNumber = "222", Status = "Activo", PendingAmount = 1000, ClientId = Guid.NewGuid() };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<SavingsAccount>)new List<SavingsAccount> { account });
            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<Loan>)new List<Loan> { loan });

            _mockUserQueriesService.Setup(s => s.GetByIdAsync(It.IsAny<Guid>()))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Error = string.Empty, Data = new UserReadDto(Guid.NewGuid(), "A", "B", "C", "test@test.com", "U", "R", true, DateTime.UtcNow) });

            var result = await _service.ValidateLoanPaymentAsync(vm);

            Assert.False(result.HasError);
            Assert.Equal(1500, result.Data.EnteredAmount);
            Assert.Equal(1000, result.Data.EffectiveAmount);
        }

        [Fact]
        public async Task ProcessLoanPaymentAsync_ShouldUpdateEntitiesAndSendTwoEmails_WhenOwnersAreDifferent()
        {
            var vm = new CashierLoanPaymentConfirmViewModel
            {
                SourceAccountId = Guid.NewGuid(),
                LoanId = Guid.NewGuid(),
                SourceAccountNumber = "1111",
                LoanNumber = "2222",
                EffectiveAmount = 500,
                SourceOwnerEmail = "origen@test.com",
                LoanOwnerEmail = "destino@test.com"
            };

            var account = new SavingsAccount { Id = vm.SourceAccountId, Balance = 1000 };
            var loan = new Loan { Id = vm.LoanId, PendingAmount = 500 };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<SavingsAccount>)new List<SavingsAccount> { account });
            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<Loan>)new List<Loan> { loan });

            var result = await _service.ProcessLoanPaymentAsync(vm, Guid.NewGuid().ToString());

            Assert.False(result.HasError);
            _mockTransactionProcessor.Verify(p => p.UpdateSavingsAccountBalanceAsync(account.Id, vm.EffectiveAmount, false), Times.Once);
            _mockTransactionProcessor.Verify(p => p.UpdateLoanPendingAmountAsync(loan.Id, vm.EffectiveAmount, true), Times.Once);
            _mockEmailService.Verify(e => e.SendAsync(It.IsAny<EmailRequestDto>()), Times.Exactly(2));
        }
    }
}