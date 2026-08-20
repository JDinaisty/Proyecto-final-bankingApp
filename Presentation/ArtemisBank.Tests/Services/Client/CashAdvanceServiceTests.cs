using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.Services.Client;
using ArtemisBankLogic.ViewModels.ClientTransactionVM;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Xunit;

namespace ArtemisBank.Tests.Services.Client
{
    public class CashAdvanceServiceTests
    {
        private readonly Mock<IGenericReadRepository<CreditCard>> _mockCardReadRepo;
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockAccountReadRepo;
        private readonly Mock<ITransactionProcessingService> _mockTransactionProcessor;
        private readonly Mock<IEmailService> _mockEmailService;
        private readonly Mock<ILogger<CashAdvanceService>> _mockLogger;
        private readonly CashAdvanceService _service;

        public CashAdvanceServiceTests()
        {
            _mockCardReadRepo = new Mock<IGenericReadRepository<CreditCard>>();
            _mockAccountReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockTransactionProcessor = new Mock<ITransactionProcessingService>();
            _mockEmailService = new Mock<IEmailService>();
            _mockLogger = new Mock<ILogger<CashAdvanceService>>();

            _service = new CashAdvanceService(
                _mockCardReadRepo.Object,
                _mockAccountReadRepo.Object,
                _mockTransactionProcessor.Object,
                _mockEmailService.Object,
                _mockLogger.Object
            );
        }

        [Fact]
        public async Task ProcessCashAdvanceAsync_ShouldReturnError_WhenAmountIsZeroOrLess()
        {
            var vm = new CashAdvanceViewModel { Amount = 0 };
            var result = await _service.ProcessCashAdvanceAsync(vm, Guid.NewGuid().ToString());

            Assert.True(result.HasError);
            Assert.Equal("El monto del avance debe ser mayor que cero.", result.Error);
        }

        [Fact]
        public async Task ProcessCashAdvanceAsync_ShouldReturnError_WhenCardDoesNotExist()
        {
            var vm = new CashAdvanceViewModel { Amount = 500 };
            _mockCardReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync((CreditCard?)null);

            var result = await _service.ProcessCashAdvanceAsync(vm, Guid.NewGuid().ToString());

            Assert.True(result.HasError);
            Assert.Equal("La tarjeta seleccionada no existe o no le pertenece.", result.Error);
        }

        [Fact]
        public async Task ProcessCashAdvanceAsync_ShouldReturnError_WhenCardIsNotActive()
        {
            var vm = new CashAdvanceViewModel { Amount = 500 };
            var card = new CreditCard { Status = "Inactiva" };

            _mockCardReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(card);

            var result = await _service.ProcessCashAdvanceAsync(vm, Guid.NewGuid().ToString());

            Assert.True(result.HasError);
            Assert.Equal("La tarjeta seleccionada no se encuentra activa.", result.Error);
        }

        [Fact]
        public async Task ProcessCashAdvanceAsync_ShouldReturnError_WhenCardIsExpired()
        {
            var vm = new CashAdvanceViewModel { Amount = 500 };
            var card = new CreditCard { Status = "Activa", ExpirationDate = "01/20" };

            _mockCardReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(card);

            var result = await _service.ProcessCashAdvanceAsync(vm, Guid.NewGuid().ToString());

            Assert.True(result.HasError);
            Assert.Equal("La tarjeta seleccionada se encuentra vencida.", result.Error);
        }

        [Fact]
        public async Task ProcessCashAdvanceAsync_ShouldReturnError_WhenAccountDoesNotExist()
        {
            var vm = new CashAdvanceViewModel { Amount = 500 };
            var card = new CreditCard { Status = "Activa", ExpirationDate = "12/99" };

            _mockCardReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(card);
            _mockAccountReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync((SavingsAccount?)null);

            var result = await _service.ProcessCashAdvanceAsync(vm, Guid.NewGuid().ToString());

            Assert.True(result.HasError);
            Assert.Equal("La cuenta de ahorro seleccionada no existe o no le pertenece.", result.Error);
        }

        [Fact]
        public async Task ProcessCashAdvanceAsync_ShouldReturnError_WhenAccountIsNotActive()
        {
            var vm = new CashAdvanceViewModel { Amount = 500 };
            var card = new CreditCard { Status = "Activa", ExpirationDate = "12/99" };
            var account = new SavingsAccount { Status = "Inactiva" };

            _mockCardReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(card);
            _mockAccountReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(account);

            var result = await _service.ProcessCashAdvanceAsync(vm, Guid.NewGuid().ToString());

            Assert.True(result.HasError);
            Assert.Equal("La cuenta de ahorro seleccionada no se encuentra activa.", result.Error);
        }

        [Fact]
        public async Task ProcessCashAdvanceAsync_ShouldReject_WhenAmountExceedsAvailableCredit()
        {
            var vm = new CashAdvanceViewModel { Amount = 1000 };
            // Límite = 1000. Solicitado = 1000 + 62.5 de interés = 1062.50. Debe rechazar.
            var card = new CreditCard { CardNumber = "1234567890123456", Status = "Activa", ExpirationDate = "12/99", CreditLimit = 1000, CurrentDebt = 0 };
            var account = new SavingsAccount { Status = "Activa" };

            _mockCardReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>())).ReturnsAsync(card);
            _mockAccountReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>())).ReturnsAsync(account);

            var result = await _service.ProcessCashAdvanceAsync(vm, Guid.NewGuid().ToString());

            Assert.True(result.HasError);
            Assert.Equal("El avance solicitado excede el crédito disponible de la tarjeta seleccionada.", result.Error);
            _mockTransactionProcessor.Verify(t => t.CreateConsumptionAsync(It.Is<Consumption>(c => c.Status == "RECHAZADO" && c.Amount == 1062.50m)), Times.Once);
        }

        [Fact]
        public async Task ProcessCashAdvanceAsync_ShouldProcessSuccessfully_WhenDataIsValid()
        {
            var vm = new CashAdvanceViewModel { Amount = 1000 };
            var card = new CreditCard { Id = Guid.NewGuid(), CardNumber = "1234567890123456", Status = "Activa", ExpirationDate = "12/99", CreditLimit = 5000, CurrentDebt = 0 };
            var account = new SavingsAccount { Id = Guid.NewGuid(), AccountNumber = "00000123456", Status = "Activa" };

            _mockCardReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>())).ReturnsAsync(card);
            _mockAccountReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>())).ReturnsAsync(account);

            var result = await _service.ProcessCashAdvanceAsync(vm, Guid.NewGuid().ToString());

            Assert.False(result.HasError);
            _mockTransactionProcessor.Verify(t => t.UpdateSavingsAccountBalanceAsync(account.Id, 1000, true), Times.Once);
            _mockTransactionProcessor.Verify(t => t.UpdateCreditCardDebtAsync(card.Id, 1062.50m, false), Times.Once);
            _mockTransactionProcessor.Verify(t => t.CreateTransactionAsync(It.Is<Transaction>(tr => tr.Status == "APROBADA")), Times.Once);
            _mockTransactionProcessor.Verify(t => t.CreateConsumptionAsync(It.Is<Consumption>(c => c.Status == "APROBADO")), Times.Once);
            _mockEmailService.Verify(e => e.SendAsync(It.IsAny<EmailRequestDto>()), Times.Once);
        }

        [Fact]
        public async Task ProcessCashAdvanceAsync_ShouldNotFail_WhenEmailThrowsException()
        {
            var vm = new CashAdvanceViewModel { Amount = 1000 };
            var card = new CreditCard { Id = Guid.NewGuid(), CardNumber = "1234567890123456", Status = "Activa", ExpirationDate = "12/99", CreditLimit = 5000, CurrentDebt = 0 };
            var account = new SavingsAccount { Id = Guid.NewGuid(), AccountNumber = "00000123456", Status = "Activa" };

            _mockCardReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>())).ReturnsAsync(card);
            _mockAccountReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>())).ReturnsAsync(account);
            _mockEmailService.Setup(e => e.SendAsync(It.IsAny<EmailRequestDto>())).ThrowsAsync(new Exception("SMTP Error"));

            var result = await _service.ProcessCashAdvanceAsync(vm, Guid.NewGuid().ToString());

            Assert.False(result.HasError); // Transacción exitosa a pesar del error de correo
            _mockTransactionProcessor.Verify(t => t.CreateTransactionAsync(It.IsAny<Transaction>()), Times.Once);
        }
    }
}