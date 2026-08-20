using Xunit;
using Moq;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ArtemisBankLogic.Features.HermesPay.Queries;
using ArtemisBankLogic.DTOs.General;
using Core.Domain.Entities;
using Application.Interfaces.Generics;

namespace ArtemisBank.Tests.Features.HermesPay.Queries
{
    public class CommerceQueriesTests
    {
        private readonly Mock<IGenericReadRepository<Commerce>> _mockCommerceRepo;
        private readonly Mock<IGenericReadRepository<Transaction>> _mockTransRepo;
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockSavingsRepo;

        public CommerceQueriesTests()
        {
            _mockCommerceRepo = new Mock<IGenericReadRepository<Commerce>>();
            _mockTransRepo = new Mock<IGenericReadRepository<Transaction>>();
            _mockSavingsRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
        }

        [Fact]
        public async Task GetCommerceTransactions_ShouldReturnData_WhenCommerceExists()
        {
            var handler = new GetCommerceTransactionsQueryHandler(_mockCommerceRepo.Object, _mockTransRepo.Object, _mockSavingsRepo.Object);
            var commerceId = Guid.NewGuid();
            var commerceUserId = Guid.NewGuid();
            var accountId = Guid.NewGuid();

            var query = new GetCommerceTransactionsQuery { UrlCommerceId = commerceId, Page = 1, PageSize = 10, UserRole = "Administrador" };

            _mockCommerceRepo.Setup(r => r.GetAllAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Commerce, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Commerce> { new Commerce { Id = commerceId, Name = "Tienda Prueba", ApplicationUserId = commerceUserId } });

            _mockSavingsRepo.Setup(r => r.GetAllAsync(It.IsAny<System.Linq.Expressions.Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { new SavingsAccount { Id = accountId, ClientId = commerceUserId, Type = "Principal" } });

            _mockTransRepo.Setup(r => r.GetAllAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Transaction, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Transaction> { new Transaction { SavingsAccountId = accountId, TransactionType = "CRÉDITO", Origin = "1234", TransactionDate = DateTime.UtcNow } });

            var response = await handler.Handle(query, CancellationToken.None);

            Assert.False(response.HasError);
        }
    }
}
