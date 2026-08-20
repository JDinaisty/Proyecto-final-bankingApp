using Application.Interfaces.Generics;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.UserVM;
using Core.Application.Features.Users.Commands.CreateCommerceUser;
using Core.Application.Features.Users.Commands.CreateUser;
using Core.Application.Features.Users.Commands.ToggleUserStatus;
using Core.Application.Features.Users.Commands.UpdateUser;
using Core.Domain.Entities;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ArtemisBank.Tests.Features.Users.Commands
{
    public class UserCommandHandlersTests
    {
        private readonly Mock<IUserService> _mockUserService;
        private readonly Mock<IGenericReadRepository<Commerce>> _mockCommerceReadRepo;
        private readonly Mock<IGenericWriteRepository<Commerce>> _mockCommerceWriteRepo;

        public UserCommandHandlersTests()
        {
            _mockUserService = new Mock<IUserService>();
            _mockCommerceReadRepo = new Mock<IGenericReadRepository<Commerce>>();
            _mockCommerceWriteRepo = new Mock<IGenericWriteRepository<Commerce>>();
        }

        // ==========================================
        // CreateCommerceUserCommand[cite: 8]
        // ==========================================

        [Fact]
        public async Task CreateCommerceUser_ShouldReturnError_WhenCommerceIdIsInvalid()
        {
            var handler = new CreateCommerceUserCommandHandler(_mockUserService.Object, _mockCommerceReadRepo.Object, _mockCommerceWriteRepo.Object);
            var command = new CreateCommerceUserCommand { CommerceId = "invalid-guid" };

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.True(result.HasError);
            Assert.Equal("El ID de comercio no tiene un formato válido.", result.Error);
        }

        [Fact]
        public async Task CreateCommerceUser_ShouldReturnError_WhenCommerceDoesNotExist()
        {
            var handler = new CreateCommerceUserCommandHandler(_mockUserService.Object, _mockCommerceReadRepo.Object, _mockCommerceWriteRepo.Object);
            var command = new CreateCommerceUserCommand { CommerceId = Guid.NewGuid().ToString() };

            _mockCommerceReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Commerce, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<Commerce>)new List<Commerce>());

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.True(result.HasError);
            Assert.Equal("El comercio indicado no existe.", result.Error);
        }

        [Fact]
        public async Task CreateCommerceUser_ShouldReturnError_WhenCommerceAlreadyHasUser()
        {
            var handler = new CreateCommerceUserCommandHandler(_mockUserService.Object, _mockCommerceReadRepo.Object, _mockCommerceWriteRepo.Object);
            var commerceId = Guid.NewGuid();
            var command = new CreateCommerceUserCommand { CommerceId = commerceId.ToString() };

            // Simulamos un comercio que ya tiene un ApplicationUserId asignado
            var existingCommerce = new Commerce { Id = commerceId, ApplicationUserId = Guid.NewGuid() };

            _mockCommerceReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Commerce, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<Commerce>)new List<Commerce> { existingCommerce });

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.True(result.HasError);
            Assert.Equal("Este comercio ya tiene un usuario asignado.", result.Error);
        }

        [Fact]
        public async Task CreateCommerceUser_ShouldUpdateCommerce_WhenCreationIsSuccessful()
        {
            var handler = new CreateCommerceUserCommandHandler(_mockUserService.Object, _mockCommerceReadRepo.Object, _mockCommerceWriteRepo.Object);
            var commerceId = Guid.NewGuid();
            var command = new CreateCommerceUserCommand { CommerceId = commerceId.ToString(), FirstName = "Test" };

            // Comercio sin usuario asignado
            var emptyCommerce = new Commerce { Id = commerceId, ApplicationUserId = Guid.Parse("00000000-0000-0000-0000-000000000000") };

            _mockCommerceReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Commerce, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<Commerce>)new List<Commerce> { emptyCommerce });

            var successUserResponse = new ResponseDto<UserViewModel>
            {
                HasError = false,
                Error = string.Empty,
                Data = new UserViewModel { Id = Guid.NewGuid()}
            };

            _mockUserService.Setup(s => s.CreateUserAsync(It.IsAny<UserSaveViewModel>(), "api"))
                .ReturnsAsync(successUserResponse);

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.False(result.HasError);
            _mockCommerceWriteRepo.Verify(r => r.UpdateAsync(commerceId, It.IsAny<Action<Commerce>>()), Times.Once);
        }

        // ==========================================
        // CreateUserCommand[cite: 9]
        // ==========================================

        [Fact]
        public async Task CreateUser_ShouldCallUserServiceWithCorrectData()
        {
            var handler = new CreateUserCommandHandler(_mockUserService.Object);
            var command = new CreateUserCommand { FirstName = "John", Role = "Admin" };

            _mockUserService.Setup(s => s.CreateUserAsync(It.IsAny<UserSaveViewModel>(), "api"))
                .ReturnsAsync(new ResponseDto<UserViewModel> { HasError = false, Error = string.Empty, Data = new UserViewModel() });

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.False(result.HasError);
            _mockUserService.Verify(s => s.CreateUserAsync(It.Is<UserSaveViewModel>(vm => vm.FirstName == "John" && vm.Role == "Admin"), "api"), Times.Once);
        }

        // ==========================================
        // ToggleUserStatusCommand[cite: 10]
        // ==========================================

        [Fact]
        public async Task ToggleUserStatus_ShouldCallUserService()
        {
            var handler = new ToggleUserStatusCommandHandler(_mockUserService.Object);
            var command = new ToggleUserStatusCommand { Id = "user-id-123" };

            _mockUserService.Setup(s => s.ToggleUserStatusAsync("user-id-123"))
                .ReturnsAsync(new ResponseDto { HasError = false, Error = string.Empty });

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.False(result.HasError);
            _mockUserService.Verify(s => s.ToggleUserStatusAsync("user-id-123"), Times.Once);
        }

        // ==========================================
        // UpdateUserCommand[cite: 11]
        // ==========================================

        [Fact]
        public async Task UpdateUser_ShouldReturnError_WhenUserDoesNotExist()
        {
            var handler = new UpdateUserCommandHandler(_mockUserService.Object);
            var command = new UpdateUserCommand { Id = "user-id-123" };

            _mockUserService.Setup(s => s.GetUserByIdAsync("user-id-123"))
                .ReturnsAsync(new ResponseDto<UserSaveViewModel> { HasError = true, Error = "No encontrado" });

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.True(result.HasError);
            Assert.Equal("No encontrado", result.Error);
        }

        [Fact]
        public async Task UpdateUser_ShouldPreserveRoleAndCallUpdate_WhenUserExists()
        {
            var handler = new UpdateUserCommandHandler(_mockUserService.Object);
            var command = new UpdateUserCommand { Id = Guid.NewGuid().ToString(), FirstName = "Jane" };

            // Simulamos que el usuario existe y tiene rol "Cliente"
            var existingUser = new ResponseDto<UserSaveViewModel>
            {
                HasError = false,
                Error = string.Empty,
                Data = new UserSaveViewModel { Role = "Cliente" }
            };

            _mockUserService.Setup(s => s.GetUserByIdAsync(command.Id)).ReturnsAsync(existingUser);
            _mockUserService.Setup(s => s.UpdateUserAsync(command.Id, It.IsAny<UserSaveViewModel>()))
                .ReturnsAsync(new ResponseDto<UserViewModel> { HasError = false, Error = string.Empty, Data = new UserViewModel() });

            var result = await handler.Handle(command, CancellationToken.None);

            Assert.False(result.HasError);
            _mockUserService.Verify(s => s.UpdateUserAsync(command.Id, It.Is<UserSaveViewModel>(vm => vm.Role == "Cliente" && vm.FirstName == "Jane")), Times.Once);
        }
    }
}