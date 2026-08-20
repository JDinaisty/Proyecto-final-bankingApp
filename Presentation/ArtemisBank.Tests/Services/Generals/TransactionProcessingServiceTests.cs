using Application.Interfaces.Generics;
using ArtemisBankLogic.Services;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Threading.Tasks;
using Xunit;

namespace ArtemisBank.Tests.Services
{
    public class TransactionProcessingServiceTests
    {
        private readonly Mock<IGenericWriteRepository<Transaction>> _mockTransactionWriteRepo;
        private readonly Mock<IGenericWriteRepository<SavingsAccount>> _mockSavingsWriteRepo;
        private readonly Mock<IGenericWriteRepository<CreditCard>> _mockCardWriteRepo;
        private readonly Mock<IGenericWriteRepository<Loan>> _mockLoanWriteRepo;
        private readonly Mock<IGenericWriteRepository<Consumption>> _mockConsumptionWriteRepo;
        private readonly Mock<IGenericWriteRepository<AmortizationQuota>> _mockQuotaWriteRepo;
        private readonly Mock<ILogger<TransactionProcessingService>> _mockLogger;
        private readonly TransactionProcessingService _service;

        public TransactionProcessingServiceTests()
        {
            _mockTransactionWriteRepo = new Mock<IGenericWriteRepository<Transaction>>();
            _mockSavingsWriteRepo = new Mock<IGenericWriteRepository<SavingsAccount>>();
            _mockCardWriteRepo = new Mock<IGenericWriteRepository<CreditCard>>();
            _mockLoanWriteRepo = new Mock<IGenericWriteRepository<Loan>>();
            _mockConsumptionWriteRepo = new Mock<IGenericWriteRepository<Consumption>>();
            _mockQuotaWriteRepo = new Mock<IGenericWriteRepository<AmortizationQuota>>();
            _mockLogger = new Mock<ILogger<TransactionProcessingService>>();

            _service = new TransactionProcessingService(
                _mockTransactionWriteRepo.Object,
                _mockSavingsWriteRepo.Object,
                _mockCardWriteRepo.Object,
                _mockLoanWriteRepo.Object,
                _mockConsumptionWriteRepo.Object,
                _mockQuotaWriteRepo.Object,
                _mockLogger.Object
            );
        }

        [Fact]
        public async Task CreateTransactionAsync_ShouldCallRepository()
        {
            var transaction = new Transaction();
            await _service.CreateTransactionAsync(transaction);
            _mockTransactionWriteRepo.Verify(r => r.CreateAsync(transaction), Times.Once);
        }

        [Fact]
        public async Task CreateSavingsAccountAsync_ShouldCallRepository()
        {
            var account = new SavingsAccount();
            await _service.CreateSavingsAccountAsync(account);
            _mockSavingsWriteRepo.Verify(r => r.CreateAsync(account), Times.Once);
        }

        [Theory]
        [InlineData(true, 1000, 500, 1500)] // isCredit = true, suma
        [InlineData(false, 1000, 300, 700)] // isCredit = false, resta
        public async Task UpdateSavingsAccountBalanceAsync_ShouldUpdateCorrectly(bool isCredit, decimal initialBalance, decimal amount, decimal expectedBalance)
        {
            var account = new SavingsAccount { Id = Guid.NewGuid(), Balance = initialBalance };

            _mockSavingsWriteRepo.Setup(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Action<SavingsAccount>>()))
                .Callback<Guid, Action<SavingsAccount>>((id, action) => action(account));

            await _service.UpdateSavingsAccountBalanceAsync(account.Id, amount, isCredit);

            Assert.Equal(expectedBalance, account.Balance);
        }

        [Fact]
        public async Task CancelSavingsAccountAsync_ShouldSetBalanceToZeroAndCancel()
        {
            var account = new SavingsAccount { Id = Guid.NewGuid(), Balance = 500, Status = "Activa" };

            _mockSavingsWriteRepo.Setup(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Action<SavingsAccount>>()))
                .Callback<Guid, Action<SavingsAccount>>((id, action) => action(account));

            await _service.CancelSavingsAccountAsync(account.Id);

            Assert.Equal(0, account.Balance);
            Assert.Equal("Cancelada", account.Status);
        }

        [Theory]
        [InlineData(true, 1000, 200, 800)] // isPayment = true, reduce deuda
        [InlineData(false, 1000, 500, 1500)] // isPayment = false, aumenta deuda (consumo/avance)
        public async Task UpdateCreditCardDebtAsync_ShouldUpdateCorrectly(bool isPayment, decimal initialDebt, decimal amount, decimal expectedDebt)
        {
            var card = new CreditCard { Id = Guid.NewGuid(), CurrentDebt = initialDebt };

            _mockCardWriteRepo.Setup(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Action<CreditCard>>()))
                .Callback<Guid, Action<CreditCard>>((id, action) => action(card));

            await _service.UpdateCreditCardDebtAsync(card.Id, amount, isPayment);

            Assert.Equal(expectedDebt, card.CurrentDebt);
        }

        [Fact]
        public async Task CreateConsumptionAsync_ShouldCallRepository()
        {
            var consumption = new Consumption();
            await _service.CreateConsumptionAsync(consumption);
            _mockConsumptionWriteRepo.Verify(r => r.CreateAsync(consumption), Times.Once);
        }

        [Fact]
        public async Task CreateLoanAsync_ShouldCallRepository()
        {
            var loan = new Loan();
            await _service.CreateLoanAsync(loan);
            _mockLoanWriteRepo.Verify(r => r.CreateAsync(loan), Times.Once);
        }

        [Fact]
        public async Task UpdateLoanPendingAmountAsync_ShouldIncreaseDebt_WhenNotPayment()
        {
            var loan = new Loan { Id = Guid.NewGuid(), PendingAmount = 1000, Status = "Activo" };

            _mockLoanWriteRepo.Setup(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Action<Loan>>()))
                .Callback<Guid, Action<Loan>>((id, action) => action(loan));

            await _service.UpdateLoanPendingAmountAsync(loan.Id, 500, isPayment: false);

            Assert.Equal(1500, loan.PendingAmount);
            Assert.Equal("Activo", loan.Status);
        }

        [Fact]
        public async Task UpdateLoanPendingAmountAsync_ShouldCompleteLoan_WhenDebtReachesZero()
        {
            var loan = new Loan { Id = Guid.NewGuid(), PendingAmount = 1000, Status = "Activo" };

            _mockLoanWriteRepo.Setup(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Action<Loan>>()))
                .Callback<Guid, Action<Loan>>((id, action) => action(loan));

            await _service.UpdateLoanPendingAmountAsync(loan.Id, 1000, isPayment: true);

            Assert.Equal(0, loan.PendingAmount);
            Assert.Equal("Completado", loan.Status); // Valida el cambio de estado definido
        }

        [Fact]
        public async Task UpdateLoanInterestRateAsync_ShouldUpdateRateAndAmount()
        {
            var loan = new Loan { Id = Guid.NewGuid(), AnnualInterestRate = 10m, PendingAmount = 5000m };

            _mockLoanWriteRepo.Setup(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Action<Loan>>()))
                .Callback<Guid, Action<Loan>>((id, action) => action(loan));

            await _service.UpdateLoanInterestRateAsync(loan.Id, 12.5m, 6000m);

            Assert.Equal(12.5m, loan.AnnualInterestRate);
            Assert.Equal(6000m, loan.PendingAmount);
        }

        [Fact]
        public async Task UpdateAmortizationQuotaAsync_ShouldApplyAction()
        {
            var quota = new AmortizationQuota { Id = Guid.NewGuid(), PaymentStatus = "Pendiente" };

            _mockQuotaWriteRepo.Setup(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Action<AmortizationQuota>>()))
                .Callback<Guid, Action<AmortizationQuota>>((id, action) => action(quota));

            await _service.UpdateAmortizationQuotaAsync(quota.Id, q => q.PaymentStatus = "Pagada");

            Assert.Equal("Pagada", quota.PaymentStatus);
        }
    }
}