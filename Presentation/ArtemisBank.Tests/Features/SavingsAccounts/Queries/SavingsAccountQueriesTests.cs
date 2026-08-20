using Xunit;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using ArtemisBankLogic.Features.SavingsAccounts.Queries;
using ArtemisBankLogic.DTOs.General;
using Core.Application.DTOs.SavingsAccounts;
using Core.Application.DTOs.User;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Application.Interfaces.Generics;
using AutoMapper;

namespace ArtemisBank.Tests.Features.SavingsAccounts.Queries
{
    public class SavingsAccountQueriesTests
    {
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockAccountReadRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<IMapper> _mockMapper;

        public SavingsAccountQueriesTests()
        {
            _mockAccountReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockMapper = new Mock<IMapper>();
        }

        [Fact]
        public async Task GetAllSavings_ShouldReturnPagedList_WhenRequestIsValid()
        {
            var handler = new GetAllSavingsAccountsQueryHandler(_mockAccountReadRepo.Object, _mockUserQueriesService.Object, _mockMapper.Object);
            var query = new GetAllSavingsAccountsQuery { Page = 1, PageSize = 10 };

            var accounts = new List<SavingsAccount> { new SavingsAccount { Id = Guid.NewGuid(), ClientId = Guid.NewGuid(), Status = "Activa" } };

            _mockAccountReadRepo.Setup(r => r.GetAllAsync(It.IsAny<System.Linq.Expressions.Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(accounts);

            _mockUserQueriesService.Setup(s => s.GetAllAsync(null))
                .ReturnsAsync(new ResponseDto<List<UserReadDto>> { HasError = false, Data = new List<UserReadDto>() });

            var dummyDto = (SavingsAccountReadDto)RuntimeHelpers.GetUninitializedObject(typeof(SavingsAccountReadDto));
            _mockMapper.Setup(m => m.Map<SavingsAccountReadDto>(It.IsAny<SavingsAccount>())).Returns(dummyDto);

            var response = await handler.Handle(query, CancellationToken.None);
            Assert.False(response.HasError);
        }

        [Fact]
        public async Task GetAccountTransactions_ShouldReturnTransactions_WhenAccountExists()
        {
            var handler = new GetAccountTransactionsQueryHandler(_mockAccountReadRepo.Object, _mockUserQueriesService.Object);
            var query = new GetAccountTransactionsQuery { AccountNumber = "123456789", Page = 1, PageSize = 10 };

            var account = new SavingsAccount
            {
                AccountNumber = "123456789",
                Transactions = new List<Transaction> { new Transaction { TransactionDate = DateTime.UtcNow } }
            };

            _mockAccountReadRepo.Setup(r => r.GetAllAsync(It.IsAny<System.Linq.Expressions.Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { account });

            var response = await handler.Handle(query, CancellationToken.None);
            Assert.False(response.HasError);
        }
    }
}