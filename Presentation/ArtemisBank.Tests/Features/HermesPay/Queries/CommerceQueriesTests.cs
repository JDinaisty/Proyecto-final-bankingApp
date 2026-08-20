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
using Core.Application.Interfaces.Identity;

namespace ArtemisBank.Tests.Features.HermesPay.Queries
{
    public class CommerceQueriesTests
    {
        private readonly Mock<IGenericReadRepository<Commerce>> _mockCommerceRepo;
        private readonly Mock<IGenericReadRepository<Transaction>> _mockTransRepo;
        private readonly Mock<IUserQueriesService> _mockUserRepo;

        public CommerceQueriesTests()
        {
            _mockCommerceRepo = new Mock<IGenericReadRepository<Commerce>>();
            _mockTransRepo = new Mock<IGenericReadRepository<Transaction>>();
            _mockUserRepo = new Mock<IUserQueriesService>();
        }

        [Fact]
        public async Task GetCommerceTransactions_ShouldReturnData_WhenCommerceExists()
        {
            var handler = new GetCommerceTransactionsQueryHandler(_mockCommerceRepo.Object, _mockTransRepo.Object, _mockUserRepo.Object);
            var commerceId = Guid.NewGuid();
            var query = new GetCommerceTransactionsQuery { UrlCommerceId = commerceId, Page = 1, PageSize = 10 };

            _mockCommerceRepo.Setup(r => r.GetAllAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Commerce, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Commerce> { new Commerce { Id = commerceId, Name = "Tienda Prueba" } });

            // Simulamos una transacción con Origin de 4 dígitos (requisito del filtro)
            _mockTransRepo.Setup(r => r.GetAllAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Transaction, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Transaction> { new Transaction { TransactionType = "CRÉDITO", Origin = "1234", TransactionDate = DateTime.UtcNow } });

            var response = await handler.Handle(query, CancellationToken.None);

            Assert.False(response.HasError);
        }
    }
}