using Xunit;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using ArtemisBankLogic.Features.SavingsAccounts.Commands;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using Core.Application.Interfaces.Identity;
using ArtemisBankLogic.DTOs.General;
using Core.Application.DTOs.User; // FIX CS0246: Agregado el namespace correcto

namespace ArtemisBank.Tests.Features.SavingsAccounts.Commands
{
    public class CreateSecondaryAccountCommandHandlerTests
    {
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockSavingsReadRepo;
        private readonly Mock<IGenericWriteRepository<SavingsAccount>> _mockSavingsWriteRepo;
        private readonly Mock<IGenericReadRepository<Loan>> _mockLoanReadRepo;
        private readonly Mock<IGenericWriteRepository<Transaction>> _mockTransactionWriteRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;

        private readonly CreateSecondaryAccountCommandHandler _handler;

        public CreateSecondaryAccountCommandHandlerTests()
        {
            _mockSavingsReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockSavingsWriteRepo = new Mock<IGenericWriteRepository<SavingsAccount>>();
            _mockLoanReadRepo = new Mock<IGenericReadRepository<Loan>>();
            _mockTransactionWriteRepo = new Mock<IGenericWriteRepository<Transaction>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();

            _handler = new CreateSecondaryAccountCommandHandler(
                _mockSavingsReadRepo.Object,
                _mockSavingsWriteRepo.Object,
                _mockLoanReadRepo.Object,
                _mockTransactionWriteRepo.Object,
                _mockUserQueriesService.Object
            );
        }

        // PRUEBA 1: CAMINO FELIZ (Cliente activo, tiene cuenta principal y balance > 0)
        [Fact]
        public async Task Handle_ShouldCreateAccountAndTransaction_WhenDataIsValid()
        {
            // --- ARRANGE ---
            var clientId = Guid.NewGuid();
            var command = new CreateSecondaryAccountCommand
            {
                ClientId = clientId,
                InitialBalance = 5000
            };

            // FIX CS7036: Mandamos los 9 parámetros exactos del record UserReadDto
            // Guid Id, UserName, FirstName, LastName, Identification, Email, Role, IsActive, CreatedAt
            var dummyUser = new UserReadDto(Guid.NewGuid(), "juanp", "Juan", "Pérez", "00100000000", "juan@test.com", "Cliente", true, DateTime.UtcNow);

            var userResponse = new ResponseDto<UserReadDto>
            {
                HasError = false,
                Data = dummyUser
            };

            _mockUserQueriesService.Setup(s => s.GetByIdAsync(It.IsAny<Guid>()))
                .ReturnsAsync(userResponse);

            // Simulamos que YA TIENE una cuenta Principal Activa
            var mainAccount = new SavingsAccount { ClientId = clientId, Type = "Principal", Status = "Activa" };
            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { mainAccount });

            // Simulamos que no hay préstamos
            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Loan>());

            // --- ACT ---
            var response = await _handler.Handle(command, CancellationToken.None);

            // --- ASSERT ---
            Assert.False(response.HasError);
            Assert.NotNull(response.Data);

            _mockSavingsWriteRepo.Verify(r => r.CreateAsync(It.IsAny<SavingsAccount>()), Times.Once);
            _mockTransactionWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Transaction>()), Times.Once);
        }

        // PRUEBA 2: REGLA DE NEGOCIO (El cliente NO tiene cuenta principal)
        [Fact]
        public async Task Handle_ShouldReturnError_WhenClientDoesNotHaveMainAccount()
        {
            // --- ARRANGE ---
            var clientId = Guid.NewGuid();
            var command = new CreateSecondaryAccountCommand { ClientId = clientId, InitialBalance = 0 };

            // FIX CS7036: Los 9 parámetros exactos
            var dummyUser = new UserReadDto(Guid.NewGuid(), "juanp", "Juan", "Pérez", "00100000000", "juan@test.com", "Cliente", true, DateTime.UtcNow);

            var userResponse = new ResponseDto<UserReadDto>
            {
                HasError = false,
                Data = dummyUser
            };

            _mockUserQueriesService.Setup(s => s.GetByIdAsync(It.IsAny<Guid>()))
                .ReturnsAsync(userResponse);

            // Simulamos que la base de datos de cuentas está VACÍA
            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount>());

            // --- ACT ---
            var response = await _handler.Handle(command, CancellationToken.None);

            // --- ASSERT ---
            Assert.True(response.HasError);
            Assert.Contains("El cliente debe tener una cuenta de ahorro principal activa", response.Error);

            _mockSavingsWriteRepo.Verify(r => r.CreateAsync(It.IsAny<SavingsAccount>()), Times.Never);
        }

        // PRUEBA 3: REGLA DE NEGOCIO (Usuario no existe o está inactivo)
        [Fact]
        public async Task Handle_ShouldReturnNotFound_WhenUserIsInactiveOrNull()
        {
            // --- ARRANGE ---
            var command = new CreateSecondaryAccountCommand { ClientId = Guid.NewGuid(), InitialBalance = 100 };

            // En vez de un null que molesta al compilador, devolvemos un usuario con IsActive = false
            var inactiveUser = new UserReadDto(Guid.NewGuid(), "juanp", "Juan", "Pérez", "00100000000", "juan@test.com", "Cliente", false, DateTime.UtcNow);
            var notFoundResponse = new ResponseDto<UserReadDto>
            {
                HasError = false,
                Data = inactiveUser
            };

            _mockUserQueriesService.Setup(s => s.GetByIdAsync(It.IsAny<Guid>()))
                .ReturnsAsync(notFoundResponse);

            // --- ACT ---
            var response = await _handler.Handle(command, CancellationToken.None);

            // --- ASSERT ---
            Assert.True(response.HasError);
            Assert.Equal("NOT_FOUND", response.Error); // Verificamos que se bloquee el intento

            _mockSavingsReadRepo.Verify(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()), Times.Never);
        }
    }
}