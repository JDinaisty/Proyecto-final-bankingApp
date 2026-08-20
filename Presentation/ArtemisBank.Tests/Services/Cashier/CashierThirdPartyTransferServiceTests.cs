using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Services.Cashier;
using ArtemisBankLogic.Services.Client;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using Core.Application.DTOs.User;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Xunit;

namespace ArtemisBank.Tests.Services.Cashier
{
    public class CashierThirdPartyTransferServiceTests
    {
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockSavingsReadRepo;
        private readonly Mock<IGenericWriteRepository<SavingsAccount>> _mockSavingsWriteRepo;
        private readonly Mock<IGenericWriteRepository<Transaction>> _mockTransactionWriteRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<IEmailService> _mockEmailService;

        private readonly CashierThirdPartyTransferService _service;

        public CashierThirdPartyTransferServiceTests()
        {
            _mockSavingsReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockSavingsWriteRepo = new Mock<IGenericWriteRepository<SavingsAccount>>();
            _mockTransactionWriteRepo = new Mock<IGenericWriteRepository<Transaction>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockEmailService = new Mock<IEmailService>();

            _service = new CashierThirdPartyTransferService(
                _mockSavingsReadRepo.Object,
                _mockSavingsWriteRepo.Object,
                _mockTransactionWriteRepo.Object,
                _mockUserQueriesService.Object,
                _mockEmailService.Object
            );
        }

        // --- PRUEBAS PARA ValidateThirdPartyTransferAsync ---

        [Fact]
        public async Task ValidateThirdPartyTransfer_ShouldReturnError_WhenAmountIsZeroOrLess()
        {
            var vm = new CashierThirdPartyTransferViewModel { Amount = 0, SourceAccountNumber = "123456789", DestinationAccountNumber = "987654321" };

            var result = await _service.ValidateThirdPartyTransferAsync(vm);

            Assert.True(result.HasError);
            Assert.Equal("El monto de la transacción debe ser mayor que cero.", result.ErrorMessage);
        }

        [Fact]
        public async Task ValidateThirdPartyTransfer_ShouldReturnError_WhenSourceAndDestinationAreSame()
        {
            var vm = new CashierThirdPartyTransferViewModel { Amount = 1000, SourceAccountNumber = "123456789", DestinationAccountNumber = "123456789" };

            var result = await _service.ValidateThirdPartyTransferAsync(vm);

            Assert.True(result.HasError);
            Assert.Equal("La cuenta origen y la cuenta destino no pueden ser la misma.", result.ErrorMessage);
        }

        [Fact]
        public async Task ValidateThirdPartyTransfer_ShouldReturnError_WhenSourceAccountNotFound()
        {
            var vm = new CashierThirdPartyTransferViewModel { Amount = 1000, SourceAccountNumber = "123456789", DestinationAccountNumber = "987654321" };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount>());

            var result = await _service.ValidateThirdPartyTransferAsync(vm);

            Assert.True(result.HasError);
            Assert.Equal("El número de cuenta origen ingresado no corresponde a una cuenta válida.", result.ErrorMessage);
        }

        [Fact]
        public async Task ValidateThirdPartyTransfer_ShouldReturnSuccess_WhenDataIsValid()
        {
            var vm = new CashierThirdPartyTransferViewModel { Amount = 1000, SourceAccountNumber = "123456789", DestinationAccountNumber = "987654321" };
            var sourceClientId = Guid.NewGuid();
            var destClientId = Guid.NewGuid();

            var sourceAccount = new SavingsAccount { Id = Guid.NewGuid(), AccountNumber = "123456789", Status = "Activa", Balance = 5000, ClientId = sourceClientId };
            var destAccount = new SavingsAccount { Id = Guid.NewGuid(), AccountNumber = "987654321", Status = "Activa", Balance = 1000, ClientId = destClientId };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { sourceAccount, destAccount });

            var dummySourceUser = new UserReadDto(sourceClientId, "juanp", "Juan", "Pérez", "001", "juan@test.com", "Cliente", true, DateTime.UtcNow);
            var dummyDestUser = new UserReadDto(destClientId, "mariag", "María", "Gómez", "002", "maria@test.com", "Cliente", true, DateTime.UtcNow);

            _mockUserQueriesService.Setup(s => s.GetByIdAsync(sourceClientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = dummySourceUser });
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(destClientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = dummyDestUser });

            var result = await _service.ValidateThirdPartyTransferAsync(vm);

            Assert.False(result.HasError);
            Assert.NotNull(result.Data);
            Assert.Equal("Juan Pérez", result.Data.SourceOwnerName);
            Assert.Equal("María Gómez", result.Data.DestinationOwnerName);
        }

        // --- PRUEBAS PARA ProcessThirdPartyTransferAsync ---

        [Fact]
        public async Task ProcessThirdPartyTransfer_ShouldUpdateBalancesAndCreateTransactions()
        {
            var vm = new CashierThirdPartyTransferConfirmViewModel
            {
                SourceAccountId = Guid.NewGuid(),
                DestinationAccountId = Guid.NewGuid(),
                SourceAccountNumber = "123456789",
                DestinationAccountNumber = "987654321",
                Amount = 1500,
                SourceOwnerName = "Juan Pérez",
                DestinationOwnerName = "María Gómez",
                SourceOwnerEmail = "juan@test.com",
                DestinationOwnerEmail = "maria@test.com"
            };
            var cashierId = Guid.NewGuid().ToString();

            var sourceAccount = new SavingsAccount { Id = vm.SourceAccountId, Balance = 5000 };
            var destAccount = new SavingsAccount { Id = vm.DestinationAccountId, Balance = 1000 };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { sourceAccount, destAccount });

            var result = await _service.ProcessThirdPartyTransferAsync(vm, cashierId);

            Assert.False(result.HasError);
            Assert.Equal("Transacción realizada exitosamente.", result.Error);

            // Verificamos actualización de ambas cuentas
            _mockSavingsWriteRepo.Verify(r => r.UpdateAsync(sourceAccount.Id, It.IsAny<Action<SavingsAccount>>()), Times.Once);
            _mockSavingsWriteRepo.Verify(r => r.UpdateAsync(destAccount.Id, It.IsAny<Action<SavingsAccount>>()), Times.Once);

            // Verificamos que se crearon EXACTAMENTE DOS transacciones (Débito y Crédito)
            _mockTransactionWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Transaction>()), Times.Exactly(2));

            // Verificamos envíos de correo (origen y destino)[cite: 1]
            _mockEmailService.Verify(e => e.SendAsync(It.IsAny<EmailRequestDto>()), Times.Exactly(2));
        }
    }
}
