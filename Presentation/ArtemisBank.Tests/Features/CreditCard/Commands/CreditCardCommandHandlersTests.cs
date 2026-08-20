using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.CreditCardVM;
using Core.Application.Features.CreditCards.Commands.CancelCreditCard;
using Core.Application.Features.CreditCards.Commands.CreateCreditCard;
using Core.Application.Features.CreditCards.Commands.UpdateCreditCardLimit;
using Moq;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ArtemisBank.Tests.Features.CreditCards.Commands
{
    public class CreditCardCommandHandlersTests
    {
        private readonly Mock<ICreditCardService> _mockCreditCardService;

        public CreditCardCommandHandlersTests()
        {
            _mockCreditCardService = new Mock<ICreditCardService>();
        }

        // ==========================================
        // CancelCreditCardCommand
        // ==========================================

        [Fact]
        public async Task CancelCreditCard_ShouldCallService_WithCorrectId()
        {
            var handler = new CancelCreditCardCommandHandler(_mockCreditCardService.Object);
            var command = new CancelCreditCardCommand { Id = Guid.NewGuid() };

            _mockCreditCardService.Setup(s => s.CancelAsync(command.Id))
                .ReturnsAsync(new ResponseDto { HasError = false, Error = string.Empty });

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.False(result.HasError);
            _mockCreditCardService.Verify(s => s.CancelAsync(command.Id), Times.Once);
        }

        // ==========================================
        // CreateCreditCardCommand
        // ==========================================

        [Fact]
        public async Task CreateCreditCard_ShouldCallService_WithMappedViewModelAndAdminId()
        {
            var handler = new CreateCreditCardCommandHandler(_mockCreditCardService.Object);
            var clientId = Guid.NewGuid();
            var command = new CreateCreditCardCommand { ClientId = clientId.ToString(), CreditLimit = 15000m };

            _mockCreditCardService.Setup(s => s.CreateAsync(It.IsAny<CreditCardSaveViewModel>(), "API-Admin"))
                .ReturnsAsync(new ResponseDto<CreditCardSaveViewModel>
                {
                    HasError = false,
                    Error = string.Empty,
                    Data = new CreditCardSaveViewModel()
                });

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.False(result.HasError);
            _mockCreditCardService.Verify(s => s.CreateAsync(
                It.Is<CreditCardSaveViewModel>(vm => vm.ClientId == clientId && vm.CreditLimit == 15000m),
                "API-Admin"),
                Times.Once);
        }

        [Fact]
        public async Task CreateCreditCard_ShouldThrowFormatException_WhenClientIdIsInvalidGuid()
        {
            // Nota: Dado que el handler hace Guid.Parse directamente sin TryParse, esperamos que lance la excepción.
            var handler = new CreateCreditCardCommandHandler(_mockCreditCardService.Object);
            var command = new CreateCreditCardCommand { ClientId = "invalid-guid", CreditLimit = 15000m };

            await Assert.ThrowsAsync<FormatException>(() => handler.Handle(command, CancellationToken.None));
        }

        // ==========================================
        // UpdateCreditCardLimitCommand
        // ==========================================

        [Fact]
        public async Task UpdateCreditCardLimit_ShouldCallService_WithMappedViewModel()
        {
            var handler = new UpdateCreditCardLimitCommandHandler(_mockCreditCardService.Object);
            var cardId = Guid.NewGuid();
            var command = new UpdateCreditCardLimitCommand { Id = cardId, CreditLimit = 25000m };

            _mockCreditCardService.Setup(s => s.UpdateLimitAsync(cardId, It.IsAny<CreditCardUpdateLimitViewModel>()))
                .ReturnsAsync(new ResponseDto { HasError = false, Error = string.Empty });

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.False(result.HasError);
            _mockCreditCardService.Verify(s => s.UpdateLimitAsync(
                cardId,
                It.Is<CreditCardUpdateLimitViewModel>(vm => vm.Id == cardId && vm.CreditLimit == 25000m)),
                Times.Once);
        }
    }
}