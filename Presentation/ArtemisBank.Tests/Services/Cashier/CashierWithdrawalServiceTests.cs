using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.Services;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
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
    public class CashierWithdrawalServiceTests
    {
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockSavingsReadRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<IEmailService> _mockEmailService;
        private readonly Mock<ITransactionProcessingService> _mockTransactionProcessor;
        private readonly CashierWithdrawalService _service;
        private readonly Mock<ILogger<CashierWithdrawalService>> _mockLogger;

        public CashierWithdrawalServiceTests()
        {
            _mockSavingsReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockEmailService = new Mock<IEmailService>();
            _mockTransactionProcessor = new Mock<ITransactionProcessingService>();
            _mockLogger = new Mock<ILogger<CashierWithdrawalService>>();

            _service = new CashierWithdrawalService(
                _mockSavingsReadRepo.Object,
                _mockUserQueriesService.Object,
                _mockEmailService.Object,
                _mockTransactionProcessor.Object,
                _mockLogger.Object
            );
        }

        [Fact]
        public async Task ValidateWithdrawalAsync_ShouldReturnError_WhenAmountIsZeroOrLess()
        {
            var vm = new WithdrawalViewModel { Amount = 0, SourceAccountNumber = "123456789" };
            var result = await _service.ValidateWithdrawalAsync(vm);

            Assert.True(result.HasError);
            Assert.Equal("El monto a retirar debe ser mayor que cero.", result.ErrorMessage);
        }

        [Fact]
        public async Task ValidateWithdrawalAsync_ShouldReturnError_WhenAccountIsInvalid()
        {
            var vm = new WithdrawalViewModel { Amount = 500, SourceAccountNumber = "123456789" };
            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<SavingsAccount>)new List<SavingsAccount>());

            var result = await _service.ValidateWithdrawalAsync(vm);

            Assert.True(result.HasError);
            Assert.Equal("El número de cuenta ingresado no corresponde a una cuenta válida.", result.ErrorMessage);
        }

        [Fact]
        public async Task ValidateWithdrawalAsync_ShouldReturnError_WhenInsufficientFunds()
        {
            var vm = new WithdrawalViewModel { Amount = 1000, SourceAccountNumber = "123456789" };
            var account = new SavingsAccount { AccountNumber = "123456789", Status = "Activa", Balance = 500 };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<SavingsAccount>)new List<SavingsAccount> { account });

            var result = await _service.ValidateWithdrawalAsync(vm);

            Assert.True(result.HasError);
            Assert.Equal("El monto ingresado excede el saldo disponible de la cuenta.", result.ErrorMessage);
        }

        [Fact]
        public async Task ValidateWithdrawalAsync_ShouldReturnSuccess_WhenDataIsValid()
        {
            var vm = new WithdrawalViewModel { Amount = 500, SourceAccountNumber = "123456789" };
            var clientId = Guid.NewGuid();
            var account = new SavingsAccount { Id = Guid.NewGuid(), AccountNumber = "123456789", Status = "Activa", Balance = 1000, ClientId = clientId };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<SavingsAccount>)new List<SavingsAccount> { account });

            var dummyUser = new UserReadDto(clientId, "Maria", "Gomez", "001", "maria@test", "m", "C", true, DateTime.UtcNow);
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Error = string.Empty, Data = dummyUser });

            var result = await _service.ValidateWithdrawalAsync(vm);

            Assert.False(result.HasError);
            Assert.Equal("Maria Gomez", result.Data.OwnerName);
        }

        [Fact]
        public async Task ProcessWithdrawalAsync_ShouldUpdateBalanceAndCreateTransaction()
        {
            var vm = new WithdrawalConfirmViewModel { AccountId = Guid.NewGuid(), AccountNumber = "123456789", Amount = 500, OwnerName = "Maria Gomez", ClientEmail = "maria@test.com" };
            var account = new SavingsAccount { Id = vm.AccountId, AccountNumber = "123456789", Balance = 1000 };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<SavingsAccount>)new List<SavingsAccount> { account });

            var result = await _service.ProcessWithdrawalAsync(vm, Guid.NewGuid().ToString());

            Assert.False(result.HasError);
            _mockTransactionProcessor.Verify(p => p.UpdateSavingsAccountBalanceAsync(account.Id, vm.Amount, false), Times.Once);
            _mockTransactionProcessor.Verify(p => p.CreateTransactionAsync(It.IsAny<Transaction>()), Times.Once);
        }
    }
}