using Application.Interfaces.Generics;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Services.Admin;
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
    public class DashboardServiceTests
    {
        private readonly Mock<IGenericReadRepository<Transaction>> _mockTransactionRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockSavingsRepo;
        private readonly Mock<IGenericReadRepository<Loan>> _mockLoanRepo;
        private readonly Mock<IGenericReadRepository<CreditCard>> _mockCreditCardRepo;
        private readonly Mock<ILogger<DashboardService>> _mockLogger;

        private readonly DashboardService _service;

        public DashboardServiceTests()
        {
            _mockTransactionRepo = new Mock<IGenericReadRepository<Transaction>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockSavingsRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockLoanRepo = new Mock<IGenericReadRepository<Loan>>();
            _mockCreditCardRepo = new Mock<IGenericReadRepository<CreditCard>>();
            _mockLogger = new Mock<ILogger<DashboardService>>();

            _service = new DashboardService(
                _mockTransactionRepo.Object,
                _mockUserQueriesService.Object,
                _mockSavingsRepo.Object,
                _mockLoanRepo.Object,
                _mockCreditCardRepo.Object,
                _mockLogger.Object
            );
        }

        [Fact]
        public async Task GetAdminDashboardAsync_ShouldCalculateIndicatorsCorrectly()
        {
            // ARRANGE
            var today = DateTime.Today;

            var transactions = new List<Transaction>
            {
                new Transaction { TransactionDate = today, Status = "APROBADA", TransactionType = "DÉBITO", Beneficiary = "1234" },
                new Transaction { TransactionDate = today.AddDays(-1), Status = "APROBADA", TransactionType = "DÉBITO", Beneficiary = "RETIRO" },
                new Transaction { TransactionDate = today, Status = "APROBADA", TransactionType = "CRÉDITO", Beneficiary = "DEPÓSITO" }
            };

            var activeClients = new List<UserReadDto>
            {
                new UserReadDto(Guid.NewGuid(), "client1", "Juan", "Pérez", "001", "a@a.com", "Cliente", true, DateTime.UtcNow)
            };
            var inactiveClients = new List<UserReadDto>();

            var savings = new List<SavingsAccount> { new SavingsAccount { Status = "Activa" } };
            var loans = new List<Loan> { new Loan { Status = "Activo", PendingAmount = 10000m } };
            var cards = new List<CreditCard> { new CreditCard { Status = "Activa", CurrentDebt = 5000m } };

            // FIX CS0854: Pasamos los parámetros de expresión y strings opcionales explícitamente a Moq
            _mockTransactionRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Transaction, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(transactions);

            _mockUserQueriesService.Setup(s => s.GetUsersByRoleAsync("Cliente", true))
                .ReturnsAsync(new ResponseDto<List<UserReadDto>> { HasError = false, Data = activeClients });

            _mockUserQueriesService.Setup(s => s.GetUsersByRoleAsync("Cliente", false))
                .ReturnsAsync(new ResponseDto<List<UserReadDto>> { HasError = false, Data = inactiveClients });

            _mockSavingsRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(savings);

            _mockLoanRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(loans);

            _mockCreditCardRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(cards);

            // ACT
            var result = await _service.GetAdminDashboardAsync();

            // ASSERT
            Assert.NotNull(result);
            Assert.Equal(3, result.TotalHistoricalTransactions);
            Assert.Equal(2, result.TodayTransactions);
            Assert.Equal(1, result.TotalHistoricalPayments);
            Assert.Equal(1, result.TodayPayments);
            Assert.Equal(1, result.ActiveClientsCount);
            Assert.Equal(15000m, result.AverageClientDebt);
        }

        [Fact]
        public async Task GetCashierDashboardAsync_ShouldCalculateCashierMetricsCorrectly()
        {
            // ARRANGE
            var today = DateTime.Today;
            var cashierId = Guid.NewGuid();

            var transactions = new List<Transaction>
            {
                new Transaction { TransactionDate = today, CashierId = cashierId, Status = "APROBADA", Origin = "DEPÓSITO" },
                new Transaction { TransactionDate = today, CashierId = cashierId, Status = "APROBADA", Beneficiary = "RETIRO" },
                new Transaction { TransactionDate = today, CashierId = cashierId, Status = "APROBADA", TransactionType = "DÉBITO", Beneficiary = "1234", Origin = "ACC" }
            };

            // FIX CS0854 aplicado aquí también
            _mockTransactionRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Transaction, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(transactions);

            // ACT
            var result = await _service.GetCashierDashboardAsync(cashierId.ToString());

            // ASSERT
            Assert.NotNull(result);
            Assert.Equal(3, result.TodayTransactions);
            Assert.Equal(1, result.TodayDeposits);
            Assert.Equal(1, result.TodayWithdrawals);
            Assert.Equal(1, result.TodayPayments);
        }
    }
}