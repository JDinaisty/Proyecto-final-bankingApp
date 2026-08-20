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

namespace ArtemisBank.Tests.Features.SavingsAccounts.Commands
{
    public class CancelSecondaryAccountCommandHandlerTests
    {
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockSavingsReadRepo;
        private readonly Mock<IGenericWriteRepository<SavingsAccount>> _mockSavingsWriteRepo;
        private readonly Mock<IGenericWriteRepository<Transaction>> _mockTransactionWriteRepo;
        private readonly CancelSecondaryAccountCommandHandler _handler;

        public CancelSecondaryAccountCommandHandlerTests()
        {
            _mockSavingsReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockSavingsWriteRepo = new Mock<IGenericWriteRepository<SavingsAccount>>();
            _mockTransactionWriteRepo = new Mock<IGenericWriteRepository<Transaction>>();

            _handler = new CancelSecondaryAccountCommandHandler(
                _mockSavingsReadRepo.Object,
                _mockSavingsWriteRepo.Object,
                _mockTransactionWriteRepo.Object
            );
        }

        // PRUEBA 1: CAMINO FELIZ (La cuenta tiene dinero, debe transferirlo y cancelarse)
        [Fact]
        public async Task Handle_ShouldTransferBalanceAndCancel_WhenAccountHasFunds()
        {
            // --- ARRANGE ---
            var command = new CancelSecondaryAccountCommand { AccountNumber = "987654321" };
            var clientId = Guid.NewGuid();

            var targetAccount = new SavingsAccount { Id = Guid.NewGuid(), ClientId = clientId, AccountNumber = "987654321", Type = "Secundaria", Status = "Activa", Balance = 5000 };
            var mainAccount = new SavingsAccount { Id = Guid.NewGuid(), ClientId = clientId, AccountNumber = "123456789", Type = "Principal", Status = "Activa", Balance = 1000 };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { targetAccount, mainAccount });

            // --- ACT ---
            var response = await _handler.Handle(command, CancellationToken.None);

            // --- ASSERT ---
            Assert.False(response.HasError);

            // Verificamos que se guardaron exactamente DOS transacciones (1 Débito y 1 Crédito)
            _mockTransactionWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Transaction>()), Times.Exactly(2));

            // Verificamos que se actualizó el balance de ambas cuentas y luego el estado a Cancelada (3 llamadas a UpdateAsync)
            _mockSavingsWriteRepo.Verify(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Action<SavingsAccount>>()), Times.Exactly(3));
        }

        // PRUEBA 2: CAMINO FELIZ 2 (La cuenta NO tiene dinero, solo debe cancelarse)
        [Fact]
        public async Task Handle_ShouldOnlyCancel_WhenAccountHasNoFunds()
        {
            // --- ARRANGE ---
            var command = new CancelSecondaryAccountCommand { AccountNumber = "987654321" };
            var clientId = Guid.NewGuid();

            var targetAccount = new SavingsAccount { Id = Guid.NewGuid(), ClientId = clientId, AccountNumber = "987654321", Type = "Secundaria", Status = "Activa", Balance = 0 }; // Sin balance
            var mainAccount = new SavingsAccount { Id = Guid.NewGuid(), ClientId = clientId, AccountNumber = "123456789", Type = "Principal", Status = "Activa", Balance = 1000 };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { targetAccount, mainAccount });

            // --- ACT ---
            var response = await _handler.Handle(command, CancellationToken.None);

            // --- ASSERT ---
            Assert.False(response.HasError);

            // Verificamos que NO se crearon transacciones
            _mockTransactionWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Transaction>()), Times.Never);

            // Verificamos que SOLO se actualizó el estado a Cancelada (1 llamada)
            _mockSavingsWriteRepo.Verify(r => r.UpdateAsync(targetAccount.Id, It.IsAny<Action<SavingsAccount>>()), Times.Once);
        }

        // PRUEBA 3: REGLA DE NEGOCIO (No se puede cancelar una cuenta Principal)
        [Fact]
        public async Task Handle_ShouldReturnError_WhenAccountIsPrincipal()
        {
            // --- ARRANGE ---
            var command = new CancelSecondaryAccountCommand { AccountNumber = "123456789" };

            var mainAccount = new SavingsAccount { AccountNumber = "123456789", Type = "Principal", Status = "Activa" };
            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { mainAccount });

            // --- ACT ---
            var response = await _handler.Handle(command, CancellationToken.None);

            // --- ASSERT ---
            Assert.True(response.HasError);
            Assert.Equal("Las cuentas principales no pueden ser canceladas.", response.Error);
            _mockSavingsWriteRepo.Verify(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Action<SavingsAccount>>()), Times.Never);
        }

        // PRUEBA 4: REGLA DE NEGOCIO (No encuentra cuenta principal para transferir fondos)
        [Fact]
        public async Task Handle_ShouldReturnError_WhenClientHasNoActiveMainAccount()
        {
            // --- ARRANGE ---
            var command = new CancelSecondaryAccountCommand { AccountNumber = "987654321" };

            // La secundaria existe, pero no agregamos ninguna cuenta principal a la lista simulada
            var targetAccount = new SavingsAccount { AccountNumber = "987654321", Type = "Secundaria", Status = "Activa" };
            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { targetAccount });

            // --- ACT ---
            var response = await _handler.Handle(command, CancellationToken.None);

            // --- ASSERT ---
            Assert.True(response.HasError);
            Assert.Contains("no tiene una cuenta principal activa para recibir los fondos", response.Error);
        }
    }
}