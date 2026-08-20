using Application.Interfaces.Generics;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Services.Client;
using ArtemisBankLogic.ViewModels.BeneficiaryVM;
using AutoMapper;
using Core.Application.DTOs.Beneficiaries;
using Core.Application.DTOs.User;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Xunit;

namespace ArtemisBank.Tests.Services.Client
{
    public class BeneficiaryServiceTests
    {
        private readonly Mock<IGenericReadRepository<Beneficiary>> _mockBeneficiaryReadRepo;
        private readonly Mock<IGenericWriteRepository<Beneficiary>> _mockBeneficiaryWriteRepo;
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockAccountReadRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<ILogger<BeneficiaryService>> _mockLogger;
        private readonly BeneficiaryService _service;

        public BeneficiaryServiceTests()
        {
            _mockBeneficiaryReadRepo = new Mock<IGenericReadRepository<Beneficiary>>();
            _mockBeneficiaryWriteRepo = new Mock<IGenericWriteRepository<Beneficiary>>();
            _mockAccountReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockMapper = new Mock<IMapper>();
            _mockLogger = new Mock<ILogger<BeneficiaryService>>();

            _service = new BeneficiaryService(
                _mockBeneficiaryReadRepo.Object,
                _mockBeneficiaryWriteRepo.Object,
                _mockAccountReadRepo.Object,
                _mockUserQueriesService.Object,
                _mockMapper.Object,
                _mockLogger.Object
            );
        }

        // ==========================================
        // PRUEBAS PARA: GetAllByClientIdAsync
        // ==========================================

        [Fact]
        public async Task GetAllByClientIdAsync_ShouldReturnError_WhenClientIdIsInvalid()
        {
            var result = await _service.GetAllByClientIdAsync("invalid-guid");

            Assert.True(result.HasError);
            Assert.Equal("Client ID inválido.", result.Error);
        }

        [Fact]
        public async Task GetAllByClientIdAsync_ShouldReturnData_WhenValid()
        {
            var clientId = Guid.NewGuid();
            var beneficiaries = new List<Beneficiary> { new Beneficiary { Id = Guid.NewGuid(), ClientId = clientId } };

            _mockBeneficiaryReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Beneficiary, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<Beneficiary>)beneficiaries);

            _mockMapper.Setup(m => m.Map<List<BeneficiaryReadDto>>(It.IsAny<IEnumerable<Beneficiary>>()))
                .Returns(new List<BeneficiaryReadDto> {});

            _mockMapper.Setup(m => m.Map<List<BeneficiaryViewModel>>(It.IsAny<List<BeneficiaryReadDto>>()))
                .Returns(new List<BeneficiaryViewModel> { new BeneficiaryViewModel() });

            var result = await _service.GetAllByClientIdAsync(clientId.ToString());

            Assert.False(result.HasError);
            Assert.Single(result.Data);
        }

        // ==========================================
        // PRUEBAS PARA: CreateAsync
        // ==========================================

        [Fact]
        public async Task CreateAsync_ShouldReturnError_WhenClientIdIsInvalid()
        {
            var result = await _service.CreateAsync(new BeneficiarySaveViewModel(), "invalid-guid");

            Assert.True(result.HasError);
            Assert.Equal("Client ID inválido.", result.Error);
        }

        [Fact]
        public async Task CreateAsync_ShouldReturnError_WhenAccountDoesNotExist()
        {
            _mockAccountReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync((SavingsAccount?)null);

            var result = await _service.CreateAsync(new BeneficiarySaveViewModel { AccountNumber = "000" }, Guid.NewGuid().ToString());

            Assert.True(result.HasError);
            Assert.Contains("no corresponde a una cuenta válida", result.Error);
        }

        [Fact]
        public async Task CreateAsync_ShouldReturnError_WhenAddingOwnAccount()
        {
            var clientId = Guid.NewGuid();
            var vm = new BeneficiarySaveViewModel { AccountNumber = "123456789" };
            var account = new SavingsAccount { AccountNumber = "123456789", Status = "Activa", ClientId = clientId };

            _mockAccountReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(account);

            var result = await _service.CreateAsync(vm, clientId.ToString());

            Assert.True(result.HasError);
            Assert.Contains("No puede agregar una cuenta propia", result.Error);
        }

        [Fact]
        public async Task CreateAsync_ShouldReturnError_WhenAccountIsCancelled()
        {
            var vm = new BeneficiarySaveViewModel { AccountNumber = "123456789" };
            var account = new SavingsAccount { AccountNumber = "123456789", Status = "Cancelada", ClientId = Guid.NewGuid() };

            _mockAccountReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(account);

            var result = await _service.CreateAsync(vm, Guid.NewGuid().ToString());

            Assert.True(result.HasError);
            Assert.Contains("No puede agregar una cuenta cancelada", result.Error);
        }

        [Fact]
        public async Task CreateAsync_ShouldReturnError_WhenBeneficiaryAlreadyExists()
        {
            var clientId = Guid.NewGuid();
            var ownerId = Guid.NewGuid();
            var vm = new BeneficiarySaveViewModel { AccountNumber = "123456789" };
            var account = new SavingsAccount { AccountNumber = "123456789", Status = "Activa", ClientId = ownerId };
            var existingBeneficiary = new Beneficiary { AccountNumber = "123456789" };

            _mockAccountReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(account);
            _mockBeneficiaryReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<Beneficiary, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(existingBeneficiary);

            var result = await _service.CreateAsync(vm, clientId.ToString());

            Assert.True(result.HasError);
            Assert.Contains("Esta cuenta ya se encuentra registrada", result.Error);
        }

        [Fact]
        public async Task CreateAsync_ShouldReturnError_WhenAccountOwnerDataNotFound()
        {
            var clientId = Guid.NewGuid();
            var ownerId = Guid.NewGuid();
            var vm = new BeneficiarySaveViewModel { AccountNumber = "123456789" };
            var account = new SavingsAccount { AccountNumber = "123456789", Status = "Activa", ClientId = ownerId };

            _mockAccountReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(account);
            _mockBeneficiaryReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<Beneficiary, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync((Beneficiary?)null);

            // Simulamos que el usuario dueño de la cuenta destino no existe en Identity
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(ownerId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = true, Error = "No encontrado" });

            var result = await _service.CreateAsync(vm, clientId.ToString());

            Assert.True(result.HasError);
            Assert.Contains("No se pudieron obtener los datos del titular", result.Error);
        }

        [Fact]
        public async Task CreateAsync_ShouldCreateBeneficiary_WhenDataIsValid()
        {
            var clientId = Guid.NewGuid();
            var ownerId = Guid.NewGuid();
            var vm = new BeneficiarySaveViewModel { AccountNumber = "123456789" };
            var account = new SavingsAccount { AccountNumber = "123456789", Status = "Activa", ClientId = ownerId };

            _mockAccountReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(account);

            _mockBeneficiaryReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<Beneficiary, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync((Beneficiary?)null);

            var ownerResponse = new ResponseDto<UserReadDto>
            {
                HasError = false,
                Error = string.Empty,
                Data = new UserReadDto(ownerId, "Juan", "Perez", "001", "j@p.com", "j", "C", true, DateTime.UtcNow)
            };

            _mockUserQueriesService.Setup(s => s.GetByIdAsync(ownerId)).ReturnsAsync(ownerResponse);
            _mockMapper.Setup(m => m.Map<BeneficiaryViewModel>(It.IsAny<Beneficiary>())).Returns(new BeneficiaryViewModel { AccountNumber = "123456789" });

            var result = await _service.CreateAsync(vm, clientId.ToString());

            Assert.False(result.HasError);
            _mockBeneficiaryWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Beneficiary>()), Times.Once);
        }

        // ==========================================
        // PRUEBAS PARA: DeleteAsync
        // ==========================================

        [Fact]
        public async Task DeleteAsync_ShouldReturnError_WhenClientIdIsInvalid()
        {
            var result = await _service.DeleteAsync(Guid.NewGuid(), "invalid-guid");

            Assert.True(result.HasError);
            Assert.Equal("Client ID inválido.", result.Error);
        }

        [Fact]
        public async Task DeleteAsync_ShouldReturnError_WhenBeneficiaryNotFound()
        {
            _mockBeneficiaryReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<Beneficiary, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync((Beneficiary?)null);

            var result = await _service.DeleteAsync(Guid.NewGuid(), Guid.NewGuid().ToString());

            Assert.True(result.HasError);
            Assert.Contains("Beneficiario no encontrado o no pertenece", result.Error);
        }

        [Fact]
        public async Task DeleteAsync_ShouldDelete_WhenValid()
        {
            var beneficiaryId = Guid.NewGuid();
            var clientId = Guid.NewGuid();
            var beneficiary = new Beneficiary { Id = beneficiaryId, ClientId = clientId };

            _mockBeneficiaryReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<Beneficiary, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(beneficiary);

            var result = await _service.DeleteAsync(beneficiaryId, clientId.ToString());

            Assert.False(result.HasError);
            _mockBeneficiaryWriteRepo.Verify(r => r.DeleteAsync(beneficiaryId), Times.Once);
        }
    }
}