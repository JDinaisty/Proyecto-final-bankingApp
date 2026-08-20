using Xunit;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using ArtemisBankLogic.Services;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using Core.Application.Interfaces.Identity;
using Application.Interfaces.Services;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using ArtemisBankLogic.DTOs.General;
using Core.Application.DTOs.User;
using Application.DTOs;

namespace ArtemisBank.Tests.Services.Cashier
{
    public class CashierDepositServiceTests
    {
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockSavingsReadRepo;
        private readonly Mock<IGenericWriteRepository<SavingsAccount>> _mockSavingsWriteRepo;
        private readonly Mock<IGenericWriteRepository<Transaction>> _mockTransactionWriteRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<IEmailService> _mockEmailService;

        private readonly CashierDepositService _service;

        public CashierDepositServiceTests()
        {
            _mockSavingsReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockSavingsWriteRepo = new Mock<IGenericWriteRepository<SavingsAccount>>();
            _mockTransactionWriteRepo = new Mock<IGenericWriteRepository<Transaction>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockEmailService = new Mock<IEmailService>();

            _service = new CashierDepositService(
                _mockSavingsReadRepo.Object,
                _mockSavingsWriteRepo.Object,
                _mockTransactionWriteRepo.Object,
                _mockUserQueriesService.Object,
                _mockEmailService.Object
            );
        }

        // --- PRUEBAS PARA ValidateDepositAsync ---

        [Fact]
        public async Task ValidateDepositAsync_ShouldReturnError_WhenAmountIsZeroOrLess()
        {
            // ARRANGE: Monto en 0
            var vm = new DepositViewModel { Amount = 0, DestinationAccountNumber = "123456789" };

            // ACT
            var result = await _service.ValidateDepositAsync(vm);

            // ASSERT
            Assert.True(result.HasError);
            Assert.Equal("El monto a depositar debe ser mayor que cero.", result.ErrorMessage);
        }

        [Fact]
        public async Task ValidateDepositAsync_ShouldReturnError_WhenAccountIsInvalid()
        {
            // ARRANGE: Monto válido pero cuenta no existe
            var vm = new DepositViewModel { Amount = 500, DestinationAccountNumber = "123456789" };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount>()); // Base de datos vacía

            // ACT
            var result = await _service.ValidateDepositAsync(vm);

            // ASSERT
            Assert.True(result.HasError);
            Assert.Equal("El número de cuenta ingresado no corresponde a una cuenta válida.", result.ErrorMessage);
        }

        [Fact]
        public async Task ValidateDepositAsync_ShouldReturnSuccess_WhenDataIsValid()
        {
            // ARRANGE: Todo válido
            var vm = new DepositViewModel { Amount = 500, DestinationAccountNumber = "123456789" };
            var clientId = Guid.NewGuid();
            var account = new SavingsAccount { Id = Guid.NewGuid(), AccountNumber = "123456789", Status = "Activa", ClientId = clientId };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { account });

            // Configuramos el usuario falso para que devuelva su nombre al cajero
            var dummyUser = new UserReadDto(clientId, "juanp", "Juan", "Pérez", "00100000000", "juan@test.com", "Cliente", true, DateTime.UtcNow);
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = dummyUser });

            // ACT
            var result = await _service.ValidateDepositAsync(vm);

            // ASSERT
            Assert.False(result.HasError);
            Assert.NotNull(result.Data);
            Assert.Equal("Juan Pérez", result.Data.OwnerName); // Verificamos que construyó bien el nombre
        }

        // --- PRUEBAS PARA ProcessDepositAsync ---

        [Fact]
        public async Task ProcessDepositAsync_ShouldUpdateBalanceAndCreateTransaction()
        {
            // ARRANGE
            var vm = new DepositConfirmViewModel
            {
                AccountId = Guid.NewGuid(),
                AccountNumber = "123456789",
                Amount = 1000,
                OwnerName = "Juan Pérez",
                ClientEmail = "juan@test.com"
            };
            var cashierId = Guid.NewGuid().ToString();

            var account = new SavingsAccount { Id = vm.AccountId, Balance = 5000 };
            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { account });

            // ACT
            var result = await _service.ProcessDepositAsync(vm, cashierId);

            // ASSERT
            Assert.False(result.HasError);
            Assert.Equal("Depósito realizado exitosamente.", result.Error);

            // Verificamos que se actualizó el balance y se guardó la transacción
            _mockSavingsWriteRepo.Verify(r => r.UpdateAsync(account.Id, It.IsAny<Action<SavingsAccount>>()), Times.Once);
            _mockTransactionWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Transaction>()), Times.Once);

            // Verificamos que el correo se intentó enviar
            _mockEmailService.Verify(e => e.SendAsync(It.IsAny<EmailRequestDto>()), Times.Once);
        }

        [Fact]
        public async Task ProcessDepositAsync_ShouldNotRevert_WhenEmailFails()
        {
            // ARRANGE
            var vm = new DepositConfirmViewModel { AccountId = Guid.NewGuid(), AccountNumber = "123456789", Amount = 1000 };
            var account = new SavingsAccount { Id = vm.AccountId, Balance = 5000 };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { account });

            // Simulamos que el servidor de correos estalló
            _mockEmailService.Setup(e => e.SendAsync(It.IsAny<EmailRequestDto>()))
                .ThrowsAsync(new Exception("Error crítico en el servidor SMTP"));

            // ACT
            var result = await _service.ProcessDepositAsync(vm, Guid.NewGuid().ToString());

            // ASSERT
            Assert.False(result.HasError); // NO DEBE dar error general
            Assert.Equal("El depósito fue realizado correctamente, pero no fue posible enviar el correo de notificación.", result.Error);

            // Verificamos que A PESAR DEL ERROR del correo, el dinero SÍ se depositó
            _mockSavingsWriteRepo.Verify(r => r.UpdateAsync(account.Id, It.IsAny<Action<SavingsAccount>>()), Times.Once);
            _mockTransactionWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Transaction>()), Times.Once);
        }
    }
}