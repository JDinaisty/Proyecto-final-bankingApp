using Xunit;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;
using ArtemisBankLogic.Services;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using Core.Application.Interfaces.Identity;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using Core.Application.DTOs.User;
using Application.DTOs;

namespace ArtemisBank.Tests.Services.Cashier
{
    public class CashierCreditCardPaymentServiceTests
    {
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockSavingsReadRepo;
        private readonly Mock<IGenericWriteRepository<SavingsAccount>> _mockSavingsWriteRepo;
        private readonly Mock<IGenericReadRepository<CreditCard>> _mockCreditCardReadRepo;
        private readonly Mock<IGenericWriteRepository<CreditCard>> _mockCreditCardWriteRepo;
        private readonly Mock<IGenericWriteRepository<Transaction>> _mockTransactionWriteRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<IEmailService> _mockEmailService;

        private readonly CashierCreditCardPaymentService _service;

        public CashierCreditCardPaymentServiceTests()
        {
            _mockSavingsReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockSavingsWriteRepo = new Mock<IGenericWriteRepository<SavingsAccount>>();
            _mockCreditCardReadRepo = new Mock<IGenericReadRepository<CreditCard>>();
            _mockCreditCardWriteRepo = new Mock<IGenericWriteRepository<CreditCard>>();
            _mockTransactionWriteRepo = new Mock<IGenericWriteRepository<Transaction>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockEmailService = new Mock<IEmailService>();

            _service = new CashierCreditCardPaymentService(
                _mockSavingsReadRepo.Object,
                _mockSavingsWriteRepo.Object,
                _mockCreditCardReadRepo.Object,
                _mockCreditCardWriteRepo.Object,
                _mockTransactionWriteRepo.Object,
                _mockUserQueriesService.Object,
                _mockEmailService.Object
            );
        }

        // --- PRUEBAS PARA ValidateCreditCardPaymentAsync ---

        [Fact]
        public async Task Validate_ShouldReturnError_WhenAmountIsZeroOrLess()
        {
            var vm = new CashierCreditCardPaymentViewModel { Amount = 0, SourceAccountNumber = "123456789", CreditCardNumber = "1234567890123456" };

            var result = await _service.ValidateCreditCardPaymentAsync(vm);

            Assert.True(result.HasError);
            Assert.Equal("El monto a pagar debe ser mayor que cero.", result.ErrorMessage);
        }

        [Fact]
        public async Task Validate_ShouldReturnError_WhenSourceAccountNotFound()
        {
            var vm = new CashierCreditCardPaymentViewModel { Amount = 1000, SourceAccountNumber = "123456789", CreditCardNumber = "1234567890123456" };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount>()); // Cuenta no existe

            var result = await _service.ValidateCreditCardPaymentAsync(vm);

            Assert.True(result.HasError);
            Assert.Equal("El número de cuenta ingresado no corresponde a una cuenta válida.", result.ErrorMessage);
        }

        [Fact]
        public async Task Validate_ShouldReturnError_WhenCardHasNoDebt()
        {
            var vm = new CashierCreditCardPaymentViewModel { Amount = 1000, SourceAccountNumber = "123456789", CreditCardNumber = "1234567890123456" };

            var account = new SavingsAccount { AccountNumber = "123456789", Status = "Activa", Balance = 5000 };
            var card = new CreditCard { CardNumber = "1234567890123456", Status = "Activa", CurrentDebt = 0 }; // Sin deuda

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { account });

            _mockCreditCardReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<CreditCard> { card });

            var result = await _service.ValidateCreditCardPaymentAsync(vm);

            Assert.True(result.HasError);
            Assert.Equal("La tarjeta seleccionada no tiene deuda pendiente.", result.ErrorMessage);
        }

        [Fact]
        public async Task Validate_ShouldReturnSuccess_WhenDataIsValid()
        {
            var vm = new CashierCreditCardPaymentViewModel { Amount = 1000, SourceAccountNumber = "123456789", CreditCardNumber = "1234567890123456" };
            var clientId = Guid.NewGuid();

            var account = new SavingsAccount { Id = Guid.NewGuid(), AccountNumber = "123456789", Status = "Activa", Balance = 5000, ClientId = clientId };
            var card = new CreditCard { Id = Guid.NewGuid(), CardNumber = "1234567890123456", Status = "Activa", CurrentDebt = 2000, ClientId = clientId };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { account });

            _mockCreditCardReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<CreditCard> { card });

            var dummyUser = (UserReadDto)RuntimeHelpers.GetUninitializedObject(typeof(UserReadDto));
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = dummyUser });

            var result = await _service.ValidateCreditCardPaymentAsync(vm);

            Assert.False(result.HasError);
            Assert.NotNull(result.Data);
            Assert.Equal(1000, result.Data.EffectiveAmount); // Verifica que aplicó bien el monto
        }

        // --- PRUEBAS PARA ProcessCreditCardPaymentAsync ---

        [Fact]
        public async Task Process_ShouldUpdateAccountAndCard_WhenDataIsValid()
        {
            var vm = new CashierCreditCardPaymentConfirmViewModel
            {
                SourceAccountId = Guid.NewGuid(),
                CreditCardId = Guid.NewGuid(),
                SourceAccountNumber = "123456789",
                CardLastFourDigits = "3456",
                EffectiveAmount = 1000,
                CardOwnerEmail = "cardowner@test.com",
                SourceOwnerEmail = "cardowner@test.com" // Mismo correo para evitar segundo envío
            };
            var cashierId = Guid.NewGuid().ToString();

            var account = new SavingsAccount { Id = vm.SourceAccountId, Balance = 5000 };
            var card = new CreditCard { Id = vm.CreditCardId, CurrentDebt = 2000 };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { account });

            _mockCreditCardReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<CreditCard> { card });

            var result = await _service.ProcessCreditCardPaymentAsync(vm, cashierId);

            Assert.False(result.HasError);
            Assert.Equal("Pago procesado exitosamente.", result.Error);

            // Verificamos que se actualizó el balance de la cuenta y la deuda de la tarjeta
            _mockSavingsWriteRepo.Verify(r => r.UpdateAsync(account.Id, It.IsAny<Action<SavingsAccount>>()), Times.Once);
            _mockCreditCardWriteRepo.Verify(r => r.UpdateAsync(card.Id, It.IsAny<Action<CreditCard>>()), Times.Once);
            // Verificamos que se registró la transacción de débito
            _mockTransactionWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Transaction>()), Times.Once);
        }
    }
}