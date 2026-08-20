using Xunit;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using ArtemisBankLogic.Services.Client;
using ArtemisBankLogic.ViewModels.ClientTransactionVM;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using Core.Application.Interfaces.Identity;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using Core.Application.DTOs.User;
using Application.DTOs;

namespace ArtemisBank.Tests.Services.Client
{
    public class ClientTransactionServiceTests
    {
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockSavingsReadRepo;
        private readonly Mock<IGenericWriteRepository<SavingsAccount>> _mockSavingsWriteRepo;
        private readonly Mock<IGenericReadRepository<Transaction>> _mockTransactionReadRepo;
        private readonly Mock<IGenericWriteRepository<Transaction>> _mockTransactionWriteRepo;
        private readonly Mock<IGenericReadRepository<CreditCard>> _mockCardReadRepo;
        private readonly Mock<IGenericWriteRepository<CreditCard>> _mockCardWriteRepo;
        private readonly Mock<IGenericReadRepository<Loan>> _mockLoanReadRepo;
        private readonly Mock<IGenericWriteRepository<Loan>> _mockLoanWriteRepo;
        private readonly Mock<IGenericReadRepository<AmortizationQuota>> _mockQuotaReadRepo;
        private readonly Mock<IGenericWriteRepository<AmortizationQuota>> _mockQuotaWriteRepo;
        private readonly Mock<IGenericReadRepository<Beneficiary>> _mockBeneficiaryReadRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<IEmailService> _mockEmailService;

        private readonly ClientTransactionService _service;

        public ClientTransactionServiceTests()
        {
            _mockSavingsReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockSavingsWriteRepo = new Mock<IGenericWriteRepository<SavingsAccount>>();
            _mockTransactionReadRepo = new Mock<IGenericReadRepository<Transaction>>();
            _mockTransactionWriteRepo = new Mock<IGenericWriteRepository<Transaction>>();
            _mockCardReadRepo = new Mock<IGenericReadRepository<CreditCard>>();
            _mockCardWriteRepo = new Mock<IGenericWriteRepository<CreditCard>>();
            _mockLoanReadRepo = new Mock<IGenericReadRepository<Loan>>();
            _mockLoanWriteRepo = new Mock<IGenericWriteRepository<Loan>>();
            _mockQuotaReadRepo = new Mock<IGenericReadRepository<AmortizationQuota>>();
            _mockQuotaWriteRepo = new Mock<IGenericWriteRepository<AmortizationQuota>>();
            _mockBeneficiaryReadRepo = new Mock<IGenericReadRepository<Beneficiary>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockEmailService = new Mock<IEmailService>();

            _service = new ClientTransactionService(
                _mockSavingsReadRepo.Object, _mockSavingsWriteRepo.Object,
                _mockTransactionReadRepo.Object, _mockTransactionWriteRepo.Object,
                _mockCardReadRepo.Object, _mockCardWriteRepo.Object,
                _mockLoanReadRepo.Object, _mockLoanWriteRepo.Object,
                _mockQuotaReadRepo.Object, _mockQuotaWriteRepo.Object,
                _mockBeneficiaryReadRepo.Object,
                _mockUserQueriesService.Object, _mockEmailService.Object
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
            _mockSavingsWriteRepo.Verify(r => r.UpdateAsync(sourceAccId, It.IsAny<Action<SavingsAccount>>()), Times.Once);
            _mockTransactionWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Transaction>()), Times.Exactly(2));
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
            _mockCardWriteRepo.Verify(r => r.UpdateAsync(cardId, It.IsAny<Action<CreditCard>>()), Times.Once);
            _mockTransactionWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Transaction>()), Times.Once);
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
            _mockSavingsWriteRepo.Verify(r => r.UpdateAsync(sourceAccId, It.IsAny<Action<SavingsAccount>>()), Times.Once);
            _mockSavingsWriteRepo.Verify(r => r.UpdateAsync(destAccId, It.IsAny<Action<SavingsAccount>>()), Times.Once);
            _mockTransactionWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Transaction>()), Times.Exactly(2));
        }
    }
}