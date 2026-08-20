using ArtemisBankLogic.DTOs.CreditCard;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.CreditCardVM;
using Core.Application.Features.CreditCards.Queries.GetAllCreditCards;
using Core.Application.Features.CreditCards.Queries.GetCreditCardDetails;
using Moq;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ArtemisBank.Tests.Features.CreditCards.Queries
{
    public class CreditCardQueryHandlersTests
    {
        private readonly Mock<ICreditCardService> _mockCreditCardService;

        public CreditCardQueryHandlersTests()
        {
            _mockCreditCardService = new Mock<ICreditCardService>();
        }

        // ==========================================
        // GetAllCreditCardsQuery
        // ==========================================

        [Fact]
        public async Task GetAllCreditCards_ShouldCallService_WithCorrectFilters()
        {
            var handler = new GetAllCreditCardsQueryHandler(_mockCreditCardService.Object);
            var query = new GetAllCreditCardsQuery { Status = "Activa", Identification = "001-0000000-1" };

            var mockResponse = new ResponseDto<IReadOnlyList<CreditCardViewModel>>
            {
                HasError = false,
                Error = string.Empty,
                Data = new List<CreditCardViewModel>()
            };

            _mockCreditCardService.Setup(s => s.GetAllAsync("Activa", "001-0000000-1"))
                .ReturnsAsync(mockResponse);

            var result = await handler.Handle(query, CancellationToken.None);

            Assert.False(result.HasError);
            _mockCreditCardService.Verify(s => s.GetAllAsync("Activa", "001-0000000-1"), Times.Once);
        }

        [Fact]
        public async Task GetAllCreditCards_ShouldHandleNullFilters()
        {
            var handler = new GetAllCreditCardsQueryHandler(_mockCreditCardService.Object);
            var query = new GetAllCreditCardsQuery { Status = null, Identification = null };

            var mockResponse = new ResponseDto<IReadOnlyList<CreditCardViewModel>>
            {
                HasError = false,
                Error = string.Empty,
                Data = new List<CreditCardViewModel>()
            };

            _mockCreditCardService.Setup(s => s.GetAllAsync(null, null))
                .ReturnsAsync(mockResponse);

            var result = await handler.Handle(query, CancellationToken.None);

            Assert.False(result.HasError);
            _mockCreditCardService.Verify(s => s.GetAllAsync(null, null), Times.Once);
        }

        // ==========================================
        // GetCreditCardDetailsQuery
        // ==========================================

        [Fact]
        public async Task GetCreditCardDetails_ShouldCallService_WithCorrectId()
        {
            var handler = new GetCreditCardDetailsQueryHandler(_mockCreditCardService.Object);
            var queryId = Guid.NewGuid();
            var query = new GetCreditCardDetailsQuery { Id = queryId };

            var mockResponse = new ResponseDto<CreditCardDetailsReadDto>
            {
                HasError = false,
                Error = string.Empty,
                Data = new CreditCardDetailsReadDto()
            };

            _mockCreditCardService.Setup(s => s.GetDetailsByIdAsync(queryId))
                .ReturnsAsync(mockResponse);

            var result = await handler.Handle(query, CancellationToken.None);

            Assert.False(result.HasError);
            _mockCreditCardService.Verify(s => s.GetDetailsByIdAsync(queryId), Times.Once);
        }
    }
}