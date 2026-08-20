using ArtemisBankLogic.DTOs.Commerce;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using Core.Application.Features.Commerces.Queries.GetAllCommerces;
using Core.Application.Features.Commerces.Queries.GetCommerceById;
using Moq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ArtemisBank.Tests.Features.Commerces.Queries
{
    public class CommerceQueryHandlersTests
    {
        private readonly Mock<ICommerceService> _mockCommerceService;

        public CommerceQueryHandlersTests()
        {
            _mockCommerceService = new Mock<ICommerceService>();
        }

        // ==========================================
        // GetAllCommercesQuery[cite: 27]
        // ==========================================

        [Fact]
        public async Task GetAllCommerces_ShouldCallService_WithStatusFilter()
        {
            var handler = new GetAllCommercesQueryHandler(_mockCommerceService.Object);
            var query = new GetAllCommercesQuery { Status = "activo" };

            var mockResponse = new ResponseDto<IReadOnlyList<CommerceDto>>
            {
                HasError = false,
                Error = string.Empty,
                Data = new List<CommerceDto>()
            };

            _mockCommerceService.Setup(s => s.GetAllAsync("activo"))
                .ReturnsAsync(mockResponse);

            var result = await handler.Handle(query, CancellationToken.None);

            Assert.False(result.HasError);
            _mockCommerceService.Verify(s => s.GetAllAsync("activo"), Times.Once);
        }

        [Fact]
        public async Task GetAllCommerces_ShouldHandleNullStatusFilter()
        {
            var handler = new GetAllCommercesQueryHandler(_mockCommerceService.Object);
            var query = new GetAllCommercesQuery { Status = null };

            var mockResponse = new ResponseDto<IReadOnlyList<CommerceDto>>
            {
                HasError = false,
                Error = string.Empty,
                Data = new List<CommerceDto>()
            };

            _mockCommerceService.Setup(s => s.GetAllAsync(null))
                .ReturnsAsync(mockResponse);

            var result = await handler.Handle(query, CancellationToken.None);

            Assert.False(result.HasError);
            _mockCommerceService.Verify(s => s.GetAllAsync(null), Times.Once);
        }

        // ==========================================
        // GetCommerceByIdQuery[cite: 28]
        // ==========================================

        [Fact]
        public async Task GetCommerceById_ShouldCallService_WithCorrectId()
        {
            var handler = new GetCommerceByIdQueryHandler(_mockCommerceService.Object);
            var query = new GetCommerceByIdQuery { Id = "commerce-id" };

            var mockResponse = new ResponseDto<CommerceDto>
            {
                HasError = false,
                Error = string.Empty,
                Data = new CommerceDto()
            };

            _mockCommerceService.Setup(s => s.GetByIdAsync("commerce-id"))
                .ReturnsAsync(mockResponse);

            var result = await handler.Handle(query, CancellationToken.None);

            Assert.False(result.HasError);
            _mockCommerceService.Verify(s => s.GetByIdAsync("commerce-id"), Times.Once);
        }
    }
}