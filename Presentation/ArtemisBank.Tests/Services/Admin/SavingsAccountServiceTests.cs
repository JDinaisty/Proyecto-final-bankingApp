using Xunit;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using ArtemisBankLogic.Services.Admin;
using ArtemisBankLogic.ViewModels.SavingsAccountVM;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using Core.Application.Interfaces.Identity;
using ArtemisBankLogic.DTOs.General;
using Core.Application.DTOs.User;
using Application.DTOs;
using AutoMapper;
using Microsoft.Extensions.Logging;
using ArtemisBankLogic.Interfaces.Services;

namespace ArtemisBank.Tests.Services.Admin
{
    public class SavingsAccountServiceTests
    {
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockSavingsReadRepo;
        private readonly Mock<IGenericReadRepository<Loan>> _mockLoanReadRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<ITransactionProcessingService> _mockTransactionProcessor;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<ILogger<SavingsAccountService>> _mockLogger;

        private readonly SavingsAccountService _service;

        public SavingsAccountServiceTests()
        {
            _mockSavingsReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockLoanReadRepo = new Mock<IGenericReadRepository<Loan>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockTransactionProcessor = new Mock<ITransactionProcessingService>();
            _mockMapper = new Mock<IMapper>();
            _mockLogger = new Mock<ILogger<SavingsAccountService>>();

            // CORRECCIÓN: Firma exacta de 6 argumentos del constructor real de SavingsAccountService
            _service = new SavingsAccountService(
                _mockSavingsReadRepo.Object,
                _mockLoanReadRepo.Object,
                _mockUserQueriesService.Object,
                _mockTransactionProcessor.Object,
                _mockMapper.Object,
                _mockLogger.Object
            );
        }

        [Fact]
        public async Task AssignSecondaryAccountAsync_ShouldReturnError_WhenClientHasNoPrincipalAccount()
        {
            var clientId = Guid.NewGuid();
            var vm = new SavingsAccountSaveViewModel { ClientId = clientId, InitialBalance = 1000m };

            var clientDto = new UserReadDto(clientId, "juanp", "Juan", "Pérez", "001", "juan@test.com", "Cliente", true, DateTime.UtcNow);
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = clientDto });

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount>());

            var result = await _service.AssignSecondaryAccountAsync(vm, "admin");

            Assert.True(result.HasError);
            Assert.Contains("cuenta de ahorro principal activa", result.Error);
        }

        [Fact]
        public async Task AssignSecondaryAccountAsync_ShouldCreateSecondaryAccount_WhenValid()
        {
            var clientId = Guid.NewGuid();
            var vm = new SavingsAccountSaveViewModel { ClientId = clientId, InitialBalance = 2000m };

            var clientDto = new UserReadDto(clientId, "juanp", "Juan", "Pérez", "001", "juan@test.com", "Cliente", true, DateTime.UtcNow);
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = clientDto });

            var principalAcc = new SavingsAccount { ClientId = clientId, Type = "Principal", Status = "Activa" };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { principalAcc });
            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Loan>());

            var result = await _service.AssignSecondaryAccountAsync(vm, "admin");

            Assert.False(result.HasError);

            // CORRECCIÓN: Verificaciones mediante el TransactionProcessor
            _mockTransactionProcessor.Verify(p => p.CreateSavingsAccountAsync(It.IsAny<SavingsAccount>()), Times.Once);
            _mockTransactionProcessor.Verify(p => p.CreateTransactionAsync(It.IsAny<Transaction>()), Times.Once);
        }

        [Fact]
        public async Task CancelAccountAsync_ShouldReturnError_WhenTryingToCancelPrincipal()
        {
            var accountId = Guid.NewGuid();
            var principalAcc = new SavingsAccount { Id = accountId, Type = "Principal", Status = "Activa" };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { principalAcc });

            var result = await _service.CancelAccountAsync(accountId);

            Assert.True(result.HasError);
            Assert.Equal("Las cuentas principales no pueden ser canceladas.", result.Error);
        }

        [Fact]
        public async Task CancelAccountAsync_ShouldTransferBalanceAndCancel_WhenSecondaryHasBalance()
        {
            var clientId = Guid.NewGuid();
            var secondaryId = Guid.NewGuid();
            var principalId = Guid.NewGuid();

            var secondaryAcc = new SavingsAccount { Id = secondaryId, ClientId = clientId, Type = "Secundaria", Status = "Activa", Balance = 3000m, AccountNumber = "111111111" };
            var principalAcc = new SavingsAccount { Id = principalId, ClientId = clientId, Type = "Principal", Status = "Activa", Balance = 1000m, AccountNumber = "222222222" };

            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { secondaryAcc, principalAcc });

            var result = await _service.CancelAccountAsync(secondaryId);

            Assert.False(result.HasError);

            // CORRECCIÓN: Verificaciones mediante el TransactionProcessor
            _mockTransactionProcessor.Verify(p => p.CreateTransactionAsync(It.IsAny<Transaction>()), Times.Exactly(2));
            _mockTransactionProcessor.Verify(p => p.UpdateSavingsAccountBalanceAsync(principalId, 3000m, true), Times.Once);
            _mockTransactionProcessor.Verify(p => p.CancelSavingsAccountAsync(secondaryId), Times.Once);
        }
    }
}
