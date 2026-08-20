using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.UserVM;
using Core.Application.Features.Users.Queries.GetAllUsers;
using Core.Application.Features.Users.Queries.GetCommerceUsers;
using Core.Application.Features.Users.Queries.GetUserById;
using Moq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ArtemisBank.Tests.Features.Users.Queries
{
    public class UserQueryHandlersTests
    {
        private readonly Mock<IUserService> _mockUserService;

        public UserQueryHandlersTests()
        {
            _mockUserService = new Mock<IUserService>();
        }

        // ==========================================
        // GetAllUsersQuery[cite: 12]
        // ==========================================

        [Fact]
        public async Task GetAllUsers_ShouldCallUserServiceWithRoleFilter()
        {
            var handler = new GetAllUsersQueryHandler(_mockUserService.Object);
            var query = new GetAllUsersQuery { Role = "Admin" };

            var mockResponse = new ResponseDto<IReadOnlyList<UserViewModel>>
            {
                HasError = false,
                Error = string.Empty,
                Data = new List<UserViewModel>()
            };

            _mockUserService.Setup(s => s.GetAllUsersAsync("Admin"))
                .ReturnsAsync(mockResponse);

            var result = await handler.Handle(query, CancellationToken.None);

            Assert.False(result.HasError);
            _mockUserService.Verify(s => s.GetAllUsersAsync("Admin"), Times.Once);
        }

        // ==========================================
        // GetCommerceUsersQuery[cite: 13]
        // ==========================================

        [Fact]
        public async Task GetCommerceUsers_ShouldForceCommerceRoleFilter()
        {
            var handler = new GetCommerceUsersQueryHandler(_mockUserService.Object);
            var query = new GetCommerceUsersQuery();

            var mockResponse = new ResponseDto<IReadOnlyList<UserViewModel>>
            {
                HasError = false,
                Error = string.Empty,
                Data = new List<UserViewModel>()
            };

            // Debe forzar el filtro "Comercio" ignorando cualquier otro estado interno
            _mockUserService.Setup(s => s.GetAllUsersAsync("Comercio"))
                .ReturnsAsync(mockResponse);

            var result = await handler.Handle(query, CancellationToken.None);

            Assert.False(result.HasError);
            _mockUserService.Verify(s => s.GetAllUsersAsync("Comercio"), Times.Once);
        }

        // ==========================================
        // GetUserByIdQuery[cite: 14]
        // ==========================================

        [Fact]
        public async Task GetUserById_ShouldCallUserServiceWithProvidedId()
        {
            var handler = new GetUserByIdQueryHandler(_mockUserService.Object);
            var query = new GetUserByIdQuery { Id = "user-id-123" };

            var mockResponse = new ResponseDto<UserSaveViewModel>
            {
                HasError = false,
                Error = string.Empty,
                Data = new UserSaveViewModel()
            };

            _mockUserService.Setup(s => s.GetUserByIdAsync("user-id-123"))
                .ReturnsAsync(mockResponse);

            var result = await handler.Handle(query, CancellationToken.None);

            Assert.False(result.HasError);
            _mockUserService.Verify(s => s.GetUserByIdAsync("user-id-123"), Times.Once);
        }
    }
}