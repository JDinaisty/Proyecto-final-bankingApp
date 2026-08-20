using Xunit;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArtemisBankLogic.Services.Admin;
using ArtemisBankLogic.ViewModels.UserVM;
using Application.Interfaces.Generics;
using Core.Application.Interfaces.Identity;
using Core.Application.Interfaces.Identiti;
using Core.Domain.Entities;
using AutoMapper;
using Microsoft.Extensions.Logging;
using ArtemisBankLogic.DTOs.General;
using Core.Application.DTOs.User;
using Application.DTOs.User;
using ArtemisBankLogic.Interfaces.Services;

namespace ArtemisBank.Tests.Services.Admin
{
    public class UserServiceTests
    {
        // SOLUCIÓN: Declaración estricta de tipos genéricos en los mocks para evitar errores de compilación
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<IUserManagementService> _mockUserManagementService;
        private readonly Mock<IUserStatusService> _mockUserStatusService;
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockSavingsReadRepo;
        private readonly Mock<IGenericReadRepository<Loan>> _mockLoanReadRepo;
        private readonly Mock<ITransactionProcessingService> _mockTransactionProcessor;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<ILogger<UserService>> _mockLogger;

        private readonly UserService _service;

        public UserServiceTests()
        {
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockUserManagementService = new Mock<IUserManagementService>();
            _mockUserStatusService = new Mock<IUserStatusService>();
            _mockSavingsReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockLoanReadRepo = new Mock<IGenericReadRepository<Loan>>();
            _mockTransactionProcessor = new Mock<ITransactionProcessingService>();
            _mockMapper = new Mock<IMapper>();
            _mockLogger = new Mock<ILogger<UserService>>();

            _service = new UserService(
                _mockUserQueriesService.Object,
                _mockUserManagementService.Object,
                _mockUserStatusService.Object,
                _mockSavingsReadRepo.Object,
                _mockLoanReadRepo.Object,
                _mockTransactionProcessor.Object,
                _mockMapper.Object,
                _mockLogger.Object
            );
        }

        // ==========================================
        // PRUEBAS PARA: CreateUserAsync
        // ==========================================

        [Fact]
        public async Task CreateUserAsync_ShouldReturnError_WhenRoleIsInvalid()
        {
            var vm = new UserSaveViewModel { Role = "RolInvalido", UserName = "test" };

            var result = await _service.CreateUserAsync(vm, "https://localhost");

            Assert.True(result.HasError);
            Assert.Equal("El rol especificado no es válido.", result.Error);
        }

        [Fact]
        public async Task CreateUserAsync_ShouldCreateAccountAndTransaction_WhenRoleIsClienteAndInitialAmountProvided()
        {
            // CORRECCIÓN: Se añade explicitamente el UserName al ViewModel para que el FirstOrDefault lo encuentre
            var vm = new UserSaveViewModel { Role = "Cliente", UserName = "juanp", InitialAmount = 1500m };
            var userId = Guid.NewGuid();

            _mockUserManagementService.Setup(s => s.RegisterUserAsync(It.IsAny<UserWriteDto>(), It.IsAny<string>()))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false });

            // Simulamos el listado de usuarios que devuelve Identity para buscar al recién creado
            var userDto = new UserReadDto(userId, "Juan", "Perez", "001", "j@test.com", "juanp", "Cliente", true, DateTime.UtcNow);
            var usersList = new List<UserReadDto> { userDto };
            _mockUserQueriesService.Setup(s => s.GetAllAsync(null))
                .ReturnsAsync(new ResponseDto<List<UserReadDto>> { HasError = false, Data = usersList });

            // Evitamos ciclos infinitos en el generador de números únicos simulando repositorios vacíos
            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(null)).ReturnsAsync(new List<SavingsAccount>());
            _mockLoanReadRepo.Setup(r => r.GetAllAsync(null)).ReturnsAsync(new List<Loan>());

            var result = await _service.CreateUserAsync(vm, "https://localhost");

            Assert.False(result.HasError);
            _mockTransactionProcessor.Verify(p => p.CreateSavingsAccountAsync(It.IsAny<SavingsAccount>()), Times.Once);
            _mockTransactionProcessor.Verify(p => p.CreateTransactionAsync(It.IsAny<Transaction>()), Times.Once);
        }


        // ==========================================
        // PRUEBAS PARA: UpdateUserAsync
        // ==========================================

        [Fact]
        public async Task UpdateUserAsync_ShouldApplyAdministrativeCredit_WhenAdditionalAmountIsProvided()
        {
            var clientId = Guid.NewGuid();
            var vm = new UserSaveViewModel { Role = "Cliente", AdditionalAmount = 500m };
            var accountId = Guid.NewGuid();

            _mockUserManagementService.Setup(s => s.UpdateUserAsync(It.IsAny<UserUpdateWriteDto>(), It.IsAny<string>()))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false });

            // Seteamos la cuenta de ahorros principal activa que recibirá los fondos
            var existingAccounts = new List<SavingsAccount>
            {
                new SavingsAccount { Id = accountId, ClientId = clientId, Type = "Principal", Status = "Activa", AccountNumber = "123456789" }
            };
            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(null)).ReturnsAsync(existingAccounts);

            var userDto = new UserReadDto(clientId, "juanp", "Juan", "Perez", "001", "j@test.com", "Cliente", true, DateTime.UtcNow);
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = userDto });

            var result = await _service.UpdateUserAsync(clientId.ToString(), vm);

            Assert.False(result.HasError);
            _mockTransactionProcessor.Verify(p => p.UpdateSavingsAccountBalanceAsync(accountId, 500m, true), Times.Once);
            _mockTransactionProcessor.Verify(p => p.CreateTransactionAsync(It.IsAny<Transaction>()), Times.Once);
        }

        // ==========================================
        // PRUEBAS PARA: GetAllUsersAsync
        // ==========================================

        [Fact]
        public async Task GetAllUsersAsync_ShouldFilterUsersByRole()
        {
            var usersList = new List<UserReadDto>
            {
                new UserReadDto(Guid.NewGuid(), "admin1", "A", "B", "1", "a@t.com", "Administrador", true, DateTime.UtcNow),
                new UserReadDto(Guid.NewGuid(), "cash1", "C", "D", "2", "c@t.com", "Cajero", true, DateTime.UtcNow)
            };

            _mockUserQueriesService.Setup(s => s.GetAllAsync(null))
                .ReturnsAsync(new ResponseDto<List<UserReadDto>> { HasError = false, Data = usersList });

            var expectedVms = new List<UserViewModel> { new UserViewModel { UserName = "cash1", Role = "Cajero" } };
            _mockMapper.Setup(m => m.Map<IReadOnlyList<UserViewModel>>(It.IsAny<IOrderedEnumerable<UserReadDto>>()))
                .Returns(expectedVms);

            var result = await _service.GetAllUsersAsync("Cajero");

            Assert.False(result.HasError);
            Assert.Single(result.Data);
            Assert.Equal("Cajero", result.Data[0].Role);
        }

        // ==========================================
        // PRUEBAS PARA: ToggleUserStatusAsync
        // ==========================================

        [Fact]
        public async Task ToggleUserStatusAsync_ShouldActivateUser_WhenInactive()
        {
            var userId = Guid.NewGuid();
            var userDto = new UserReadDto(userId, "user1", "Test", "User", "123", "u@test.com", "Cliente", false, DateTime.UtcNow);

            _mockUserQueriesService.Setup(s => s.GetByIdAsync(userId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = userDto });
            _mockUserStatusService.Setup(s => s.ActivateAsync(userId))
                .ReturnsAsync(new ResponseDto { HasError = false });

            var result = await _service.ToggleUserStatusAsync(userId.ToString());

            Assert.False(result.HasError);
            _mockUserStatusService.Verify(s => s.ActivateAsync(userId), Times.Once);
        }

        [Fact]
        public async Task ToggleUserStatusAsync_ShouldDeactivateUser_WhenActive()
        {
            var userId = Guid.NewGuid();
            var userDto = new UserReadDto(userId, "user1", "Test", "User", "123", "u@test.com", "Cliente", true, DateTime.UtcNow); // IsActive = true

            _mockUserQueriesService.Setup(s => s.GetByIdAsync(userId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = userDto });
            _mockUserStatusService.Setup(s => s.DesactivateAsync(userId))
                .ReturnsAsync(new ResponseDto { HasError = false });

            var result = await _service.ToggleUserStatusAsync(userId.ToString());

            Assert.False(result.HasError);
            _mockUserStatusService.Verify(s => s.DesactivateAsync(userId), Times.Once);
        }
    }
}
