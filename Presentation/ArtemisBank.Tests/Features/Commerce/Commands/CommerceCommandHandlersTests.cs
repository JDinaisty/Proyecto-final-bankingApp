using ArtemisBankLogic.DTOs.Commerce;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using Core.Application.Features.Commerces.Commands.CreateCommerce;
using Core.Application.Features.Commerces.Commands.ToggleCommerceStatus;
using Core.Application.Features.Commerces.Commands.UpdateCommerce;
using Moq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ArtemisBank.Tests.Features.Commerces.Commands
{
    public class CommerceCommandHandlersTests
    {
        private readonly Mock<ICommerceService> _mockCommerceService;

        public CommerceCommandHandlersTests()
        {
            _mockCommerceService = new Mock<ICommerceService>();
        }

        // ==========================================
        // CreateCommerceCommand[cite: 24]
        // ==========================================

        [Fact]
        public async Task CreateCommerce_ShouldCallService_WithMappedDto()
        {
            var handler = new CreateCommerceCommandHandler(_mockCommerceService.Object);
            var command = new CreateCommerceCommand
            {
                Name = "Tienda",
                Rnc = "123456",
                Email = "a@a.com",
                PhoneNumber = "809",
                Description = "Desc"
            };

            _mockCommerceService.Setup(s => s.CreateAsync(It.IsAny<CommerceWriteDto>()))
                .ReturnsAsync(new ResponseDto<CommerceDto> { HasError = false, Error = string.Empty, Data = new CommerceDto() });

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.False(result.HasError);
            _mockCommerceService.Verify(s => s.CreateAsync(
                It.Is<CommerceWriteDto>(dto => dto.Name == "Tienda" && dto.RNC == "123456" && dto.Email == "a@a.com")),
                Times.Once);
        }

        // ==========================================
        // UpdateCommerceCommand[cite: 26]
        // ==========================================

        [Fact]
        public async Task UpdateCommerce_ShouldCallService_WithMappedDtoAndId()
        {
            var handler = new UpdateCommerceCommandHandler(_mockCommerceService.Object);
            var command = new UpdateCommerceCommand
            {
                Id = "commerce-id",
                Name = "Tienda Editada",
                Rnc = "654321",
                Email = "b@b.com"
            };

            _mockCommerceService.Setup(s => s.UpdateAsync(command.Id, It.IsAny<CommerceWriteDto>()))
                .ReturnsAsync(new ResponseDto { HasError = false, Error = string.Empty });

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.False(result.HasError);
            _mockCommerceService.Verify(s => s.UpdateAsync(
                "commerce-id",
                It.Is<CommerceWriteDto>(dto => dto.Name == "Tienda Editada" && dto.RNC == "654321")),
                Times.Once);
        }

        // ==========================================
        // ToggleCommerceStatusCommand[cite: 25]
        // ==========================================

        [Fact]
        public async Task ToggleCommerceStatus_ShouldCallService_WithIdAndStatus()
        {
            var handler = new ToggleCommerceStatusCommandHandler(_mockCommerceService.Object);
            var command = new ToggleCommerceStatusCommand { Id = "commerce-id", Status = false };

            _mockCommerceService.Setup(s => s.ToggleStatusAsync(command.Id, command.Status))
                .ReturnsAsync(new ResponseDto { HasError = false, Error = string.Empty });

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.False(result.HasError);
            _mockCommerceService.Verify(s => s.ToggleStatusAsync("commerce-id", false), Times.Once);
        }
    }
}