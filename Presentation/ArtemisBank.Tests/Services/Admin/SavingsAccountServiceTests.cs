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

namespace ArtemisBank.Tests.Services.Admin
{
    public class SavingsAccountServiceTests
    {
        private readonly Mock<IGenericWriteRepository<SavingsAccount>> _mockSavingsWriteRepo;
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockSavingsReadRepo;
        private readonly Mock<IGenericWriteRepository<Transaction>> _mockTransactionWriteRepo;
        private readonly Mock<IGenericReadRepository<Loan>> _mockLoanReadRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<ILogger<SavingsAccountService>> _mockLogger;

        private readonly SavingsAccountService _service;

        public SavingsAccountServiceTests()
        {
            _mockSavingsWriteRepo = new Mock<IGenericWriteRepository<SavingsAccount>>();
            _mockSavingsReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockTransactionWriteRepo = new Mock<IGenericWriteRepository<Transaction>>();
            _mockLoanReadRepo = new Mock<IGenericReadRepository<Loan>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockMapper = new Mock<IMapper>();
            _mockLogger = new Mock<ILogger<SavingsAccountService>>();

            _service = new SavingsAccountService(
                _mockSavingsWriteRepo.Object,
                _mockSavingsReadRepo.Object,
                _mockTransactionWriteRepo.Object,
                _mockLoanReadRepo.Object,
                _mockUserQueriesService.Object,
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

            // Se pasan los parámetros explícitos para evitar el error CS0854 de Moq
            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { principalAcc });
            _mockLoanReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Loan, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Loan>());

            var result = await _service.AssignSecondaryAccountAsync(vm, "admin");

            Assert.False(result.HasError);
            _mockSavingsWriteRepo.Verify(r => r.CreateAsync(It.IsAny<SavingsAccount>()), Times.Once);
            _mockTransactionWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Transaction>()), Times.Once);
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
            _mockTransactionWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Transaction>()), Times.Exactly(2));
            _mockSavingsWriteRepo.Verify(r => r.UpdateAsync(principalId, It.IsAny<Action<SavingsAccount>>()), Times.Once);
            _mockSavingsWriteRepo.Verify(r => r.UpdateAsync(secondaryId, It.IsAny<Action<SavingsAccount>>()), Times.Once);
        }
    }
}