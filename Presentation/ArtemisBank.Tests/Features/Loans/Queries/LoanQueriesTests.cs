using Application.Interfaces.Generics;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.DTOs.Loan;
using ArtemisBankLogic.Features.Loans.Queries;
using AutoMapper;
using Core.Application.DTOs.Loans;
using Core.Application.DTOs.User;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ArtemisBank.Tests.Features.Loans.Queries
{
    public class LoanQueriesTests
    {
        private readonly Mock<IGenericReadRepository<Loan>> _mockLoanReadRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<IMapper> _mockMapper;

        public LoanQueriesTests()
        {
            _mockLoanReadRepo = new Mock<IGenericReadRepository<Loan>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockMapper = new Mock<IMapper>();
        }

        // --- PRUEBAS PARA GetAllLoansQueryHandler ---
        [Fact]
        public async Task GetAllLoans_ShouldReturnPagedList_WhenRequestIsValid()
        {
            // ARRANGE
            var handler = new GetAllLoansQueryHandler(_mockLoanReadRepo.Object, _mockUserQueriesService.Object, _mockMapper.Object);
            var query = new GetAllLoansQuery { Page = 1, PageSize = 10 };

            var loans = new List<Loan> { new Loan { Id = Guid.NewGuid(), Status = "Activo" } };

            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(loans);

            _mockUserQueriesService.Setup(s => s.GetAllAsync(null))
                .ReturnsAsync(new ResponseDto<List<UserReadDto>> { HasError = false, Data = new List<UserReadDto>() });

            // Simulamos el mapeo usando GetUninitializedObject para ignorar los 14 parámetros del constructor del record
            var dummyDto = (LoanReadDto)RuntimeHelpers.GetUninitializedObject(typeof(LoanReadDto));
            _mockMapper.Setup(m => m.Map<LoanReadDto>(It.IsAny<Loan>()))
                .Returns(dummyDto);

            // ACT
            var response = await handler.Handle(query, CancellationToken.None);

            // ASSERT
            Assert.False(response.HasError);
            Assert.NotNull(response.Data);
        }

        // --- PRUEBAS PARA GetLoanByIdQueryHandler ---
        [Fact]
        public async Task GetLoanById_ShouldReturnLoanDetails_WhenIdIsValid()
        {
            // ARRANGE
            var handler = new GetLoanByIdQueryHandler(_mockLoanReadRepo.Object, _mockUserQueriesService.Object, _mockMapper.Object);
            var loanId = Guid.NewGuid();
            var query = new GetLoanByIdQuery { Id = loanId.ToString() };

            var loan = new Loan { Id = loanId, ClientId = Guid.NewGuid(), AmortizationQuotas = new List<AmortizationQuota>() };

            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Loan> { loan });

            // Usamos también GetUninitializedObject para el UserReadDto por seguridad
            var dummyUser = (UserReadDto)RuntimeHelpers.GetUninitializedObject(typeof(UserReadDto));
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(It.IsAny<Guid>()))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = dummyUser });

            var dummyDetailsDto = (LoanDetailsReadDto)RuntimeHelpers.GetUninitializedObject(typeof(LoanDetailsReadDto));
            _mockMapper.Setup(m => m.Map<LoanDetailsReadDto>(It.IsAny<Loan>()))
                .Returns(dummyDetailsDto);

            // ACT
            var response = await handler.Handle(query, CancellationToken.None);

            // ASSERT
            Assert.False(response.HasError);
            Assert.NotNull(response.Data);
        }

        [Fact]
        public async Task GetLoanById_ShouldReturnNotFound_WhenLoanDoesNotExist()
        {
            // ARRANGE
            var handler = new GetLoanByIdQueryHandler(_mockLoanReadRepo.Object, _mockUserQueriesService.Object, _mockMapper.Object);
            var query = new GetLoanByIdQuery { Id = Guid.NewGuid().ToString() };

            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Loan>());

            // ACT
            var response = await handler.Handle(query, CancellationToken.None);

            // ASSERT
            Assert.True(response.HasError);
            Assert.Equal("NOT_FOUND", response.Error);
        }
    }
}