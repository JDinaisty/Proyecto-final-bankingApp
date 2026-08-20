using Application.DTOs.User;
using ArtemisBankLogic.DTOs.Api;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Identiti;
using Core.Application.Features.Account.Commands.Authenticate;
using Core.Application.Features.Account.Commands.ConfirmAccount;
using Core.Application.Features.Account.Commands.ForgotPassword;
using Core.Application.Features.Account.Commands.ResetPassword;
using Core.Application.Interfaces.Identiti;
using Moq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ArtemisBank.Tests.Features.Account.Commands
{
    public class AccountCommandHandlersTests
    {
        private readonly Mock<IApiAuthenticationService> _mockApiAuthService;
        private readonly Mock<IUserStatusService> _mockUserStatusService;
        private readonly Mock<ICredentialRecoveryService> _mockCredentialRecoveryService;

        public AccountCommandHandlersTests()
        {
            _mockApiAuthService = new Mock<IApiAuthenticationService>();
            _mockUserStatusService = new Mock<IUserStatusService>();
            _mockCredentialRecoveryService = new Mock<ICredentialRecoveryService>();
        }

        // ==========================================
        // AuthenticateCommand[cite: 20]
        // ==========================================

        [Fact]
        public async Task Authenticate_ShouldCallService_WithMappedRequest()
        {
            var handler = new AuthenticateCommandHandler(_mockApiAuthService.Object);
            var command = new AuthenticateCommand { UserName = "admin", Password = "123" };

            _mockApiAuthService.Setup(s => s.AuthenticateApiAsync(It.IsAny<AuthenticationRequest>()))
                .ReturnsAsync(new ResponseDto<object> { HasError = false, Error = string.Empty, Data = new object() });

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.False(result.HasError);
            _mockApiAuthService.Verify(s => s.AuthenticateApiAsync(
                It.Is<AuthenticationRequest>(req => req.UserName == "admin" && req.Password == "123")),
                Times.Once);
        }

        // ==========================================
        // ConfirmAccountCommand[cite: 21]
        // ==========================================

        [Fact]
        public async Task ConfirmAccount_ShouldCallService_WithUserNameAndToken()
        {
            var handler = new ConfirmAccountCommandHandler(_mockUserStatusService.Object);
            var command = new ConfirmAccountCommand { userName = "user1", Token = "abc-123" };

            _mockUserStatusService.Setup(s => s.ConfrimAccountAsync(command.userName, command.Token))
                .ReturnsAsync(new ResponseDto { HasError = false, Error = string.Empty });

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.False(result.HasError);
            _mockUserStatusService.Verify(s => s.ConfrimAccountAsync("user1", "abc-123"), Times.Once);
        }

        // ==========================================
        // ForgotPasswordCommand[cite: 22]
        // ==========================================

        [Fact]
        public async Task ForgotPassword_ShouldCallService_WithMappedDto()
        {
            var handler = new ForgotPasswordCommandHandler(_mockCredentialRecoveryService.Object);
            var command = new ForgotPasswordCommand { UserName = "user1", Origin = "web" };

            _mockCredentialRecoveryService.Setup(s => s.ForgotPasswordAsync(It.IsAny<ForgotPasswordRequestDto>()))
                .ReturnsAsync(new ResponseDto { HasError = false, Error = string.Empty });

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.False(result.HasError);
            _mockCredentialRecoveryService.Verify(s => s.ForgotPasswordAsync(
                It.Is<ForgotPasswordRequestDto>(dto => dto.UserName == "user1" && dto.origin == "web")),
                Times.Once);
        }

        // ==========================================
        // ResetPasswordCommand[cite: 23]
        // ==========================================

        [Fact]
        public async Task ResetPassword_ShouldReturnError_WhenPasswordsDoNotMatch()
        {
            var handler = new ResetPasswordCommandHandler(_mockCredentialRecoveryService.Object);
            var command = new ResetPasswordCommand { Password = "Pass1", ConfirmPassword = "Pass2" };

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.True(result.HasError);
            Assert.Equal("Las contraseñas no coinciden.", result.Error);
            _mockCredentialRecoveryService.Verify(s => s.ResetPasswordAsync(It.IsAny<ResetPasswordRequestDto>()), Times.Never);
        }

        [Fact]
        public async Task ResetPassword_ShouldCallService_WhenPasswordsMatch()
        {
            var handler = new ResetPasswordCommandHandler(_mockCredentialRecoveryService.Object);
            var command = new ResetPasswordCommand
            {
                UserName = "user1",
                Token = "token123",
                Password = "Pass1",
                ConfirmPassword = "Pass1"
            };

            _mockCredentialRecoveryService.Setup(s => s.ResetPasswordAsync(It.IsAny<ResetPasswordRequestDto>()))
                .ReturnsAsync(new ResponseDto { HasError = false, Error = string.Empty });

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.False(result.HasError);
            _mockCredentialRecoveryService.Verify(s => s.ResetPasswordAsync(
                It.Is<ResetPasswordRequestDto>(dto => dto.UserId == "user1" && dto.token == "token123" && dto.NewPassword == "Pass1")),
                Times.Once);
        }
    }
}