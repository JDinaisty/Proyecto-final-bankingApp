using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services; // Necesario para ITransactionProcessingService
using ArtemisBankLogic.Services.Client;
using ArtemisBankLogic.ViewModels.ClientTransactionVM;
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

namespace ArtemisBank.Tests.Services.Client
{
    public class ClientTransactionServiceTests
    {
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockSavingsReadRepo;
        private readonly Mock<IGenericReadRepository<CreditCard>> _mockCardReadRepo;
        private readonly Mock<IGenericReadRepository<Loan>> _mockLoanReadRepo;
        private readonly Mock<IGenericReadRepository<AmortizationQuota>> _mockQuotaReadRepo;
        private readonly Mock<IGenericReadRepository<Beneficiary>> _mockBeneficiaryReadRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<IEmailService> _mockEmailService;
        private readonly Mock<ITransactionProcessingService> _mockTransactionProcessor;
        private readonly Mock<ILogger<ClientTransactionService>> _mockLogger;

        private readonly ClientTransactionService _service;

        public ClientTransactionServiceTests()
        {
            _mockSavingsReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockCardReadRepo = new Mock<IGenericReadRepository<CreditCard>>();
            _mockLoanReadRepo = new Mock<IGenericReadRepository<Loan>>();
            _mockQuotaReadRepo = new Mock<IGenericReadRepository<AmortizationQuota>>();
            _mockBeneficiaryReadRepo = new Mock<IGenericReadRepository<Beneficiary>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockEmailService = new Mock<IEmailService>();
            _mockTransactionProcessor = new Mock<ITransactionProcessingService>();
            _mockLogger = new Mock<ILogger<ClientTransactionService>>();


            // CORRECCIÓN: Firma exacta de 8 argumentos del constructor real de ClientTransactionService
            _service = new ClientTransactionService(
                _mockSavingsReadRepo.Object,
                _mockCardReadRepo.Object,
                _mockLoanReadRepo.Object,
                _mockQuotaReadRepo.Object,
                _mockBeneficiaryReadRepo.Object,
                _mockUserQueriesService.Object,
                _mockEmailService.Object,
                _mockTransactionProcessor.Object,
                _mockLogger.Object
            );
        }

        [Fact]
        public async Task ExpressTransferAsync_ShouldUpdateBalancesAndCreateTransactions_WhenValid()
        {
            var clientId = Guid.NewGuid();
            var destClientId = Guid.NewGuid();
            var sourceAccId = Guid.NewGuid();

            var vm = new TransactionExpressViewModel
            {
                SourceAccountId = sourceAccId,
                DestinationAccountNumber = "987654321",
                Amount = 1000m
            };

            var sourceAccount = new SavingsAccount { Id = sourceAccId, ClientId = clientId, AccountNumber = "123456789", Status = "Activa", Balance = 5000m };
            var destAccount = new SavingsAccount { Id = Guid.NewGuid(), ClientId = destClientId, AccountNumber = "987654321", Status = "Activa", Balance = 500m };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { sourceAccount, destAccount });

            var destUser = new UserReadDto(destClientId, "mariag", "María", "Gómez", "002", "maria@test.com", "Cliente", true, DateTime.UtcNow);
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(destClientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = destUser });

            var sourceUser = new UserReadDto(clientId, "juanp", "Juan", "Pérez", "001", "juan@test.com", "Cliente", true, DateTime.UtcNow);
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = sourceUser });

            var result = await _service.ExpressTransferAsync(vm, clientId);

            Assert.False(result.HasError);

            // CORRECCIÓN: Verificación utilizando el TransactionProcessor
            _mockTransactionProcessor.Verify(p => p.UpdateSavingsAccountBalanceAsync(sourceAccId, vm.Amount, false), Times.Once);
            _mockTransactionProcessor.Verify(p => p.UpdateSavingsAccountBalanceAsync(destAccount.Id, vm.Amount, true), Times.Once);
            _mockTransactionProcessor.Verify(p => p.CreateTransactionAsync(It.IsAny<Transaction>()), Times.Exactly(2));
        }

        [Fact]
        public async Task PayCreditCardAsync_ShouldApplyNoOverpayAndProcessPayment_WhenValid()
        {
            var clientId = Guid.NewGuid();
            var sourceAccId = Guid.NewGuid();
            var cardId = Guid.NewGuid();

            var vm = new CreditCardPaymentViewModel
            {
                SourceAccountId = sourceAccId,
                DestinationCreditCardId = cardId,
                Amount = 5000m
            };

            var sourceAccount = new SavingsAccount { Id = sourceAccId, ClientId = clientId, AccountNumber = "123456789", Status = "Activa", Balance = 10000m };
            var destCard = new CreditCard { Id = cardId, ClientId = clientId, CardNumber = "1234567890123456", Status = "Activa", CurrentDebt = 2000m };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { sourceAccount });
            _mockCardReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<CreditCard> { destCard });

            var user = new UserReadDto(clientId, "juanp", "Juan", "Pérez", "001", "juan@test.com", "Cliente", true, DateTime.UtcNow);
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = user });

            var result = await _service.PayCreditCardAsync(vm, clientId);

            Assert.False(result.HasError);

            // CORRECCIÓN: Verificación mediante el TransactionProcessor
            _mockTransactionProcessor.Verify(p => p.UpdateCreditCardDebtAsync(cardId, 2000m, true), Times.Once);
            _mockTransactionProcessor.Verify(p => p.CreateTransactionAsync(It.IsAny<Transaction>()), Times.Once);
        }

        [Fact]
        public async Task OwnTransferAsync_ShouldTransferBetweenOwnAccounts_WhenValid()
        {
            var clientId = Guid.NewGuid();
            var sourceAccId = Guid.NewGuid();
            var destAccId = Guid.NewGuid();

            var vm = new TransferViewModel
            {
                SourceAccountId = sourceAccId,
                DestinationAccountId = destAccId,
                Amount = 1500m
            };

            var sourceAccount = new SavingsAccount { Id = sourceAccId, ClientId = clientId, AccountNumber = "111111111", Status = "Activa", Balance = 5000m };
            var destAccount = new SavingsAccount { Id = destAccId, ClientId = clientId, AccountNumber = "222222222", Status = "Activa", Balance = 1000m };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { sourceAccount, destAccount });

            var user = new UserReadDto(clientId, "juanp", "Juan", "Pérez", "001", "juan@test.com", "Cliente", true, DateTime.UtcNow);
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = user });

            var result = await _service.OwnTransferAsync(vm, clientId);

            Assert.False(result.HasError);

            // CORRECCIÓN: Verificación mediante el TransactionProcessor
            _mockTransactionProcessor.Verify(p => p.UpdateSavingsAccountBalanceAsync(sourceAccId, vm.Amount, false), Times.Once);
            _mockTransactionProcessor.Verify(p => p.UpdateSavingsAccountBalanceAsync(destAccId, vm.Amount, true), Times.Once);
            _mockTransactionProcessor.Verify(p => p.CreateTransactionAsync(It.IsAny<Transaction>()), Times.Exactly(2));
        }
    }
}