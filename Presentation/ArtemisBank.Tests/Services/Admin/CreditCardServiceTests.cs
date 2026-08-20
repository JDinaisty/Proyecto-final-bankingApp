using Xunit;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using ArtemisBankLogic.Services.Admin;
using ArtemisBankLogic.ViewModels.CreditCardVM;
using ArtemisBankLogic.DTOs.CreditCard;
using Application.Interfaces.Generics;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using AutoMapper;
using Microsoft.Extensions.Logging;
using ArtemisBankLogic.DTOs.General;
using Core.Application.DTOs.User;

namespace ArtemisBank.Tests.Services.Admin
{
    public class CreditCardServiceTests
    {
        // SOLUCIÓN: Definición explícita de tipos genéricos en los mocks
        private readonly Mock<IGenericReadRepository<CreditCard>> _mockCardReadRepo;
        private readonly Mock<IGenericWriteRepository<CreditCard>> _mockCardWriteRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<ILogger<CreditCardService>> _mockLogger;

        private readonly CreditCardService _service;

        public CreditCardServiceTests()
        {
            _mockCardReadRepo = new Mock<IGenericReadRepository<CreditCard>>();
            _mockCardWriteRepo = new Mock<IGenericWriteRepository<CreditCard>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockMapper = new Mock<IMapper>();
            _mockLogger = new Mock<ILogger<CreditCardService>>();

            _service = new CreditCardService(
                _mockCardReadRepo.Object,
                _mockCardWriteRepo.Object,
                _mockUserQueriesService.Object,
                _mockMapper.Object,
                _mockLogger.Object
            );
        }

        // ==========================================
        // PRUEBAS PARA: CreateAsync
        // ==========================================

        [Fact]
        public async Task CreateAsync_ShouldReturnError_WhenClientNotFound()
        {
            var clientId = Guid.NewGuid();
            var vm = new CreditCardSaveViewModel { ClientId = clientId, CreditLimit = 50000m };

            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = true });

            var result = await _service.CreateAsync(vm, "admin-id");

            Assert.True(result.HasError);
            Assert.Equal("El cliente no existe en el sistema.", result.Error);
        }

        [Fact]
        public async Task CreateAsync_ShouldReturnError_WhenClientIsInactive()
        {
            var clientId = Guid.NewGuid();
            var vm = new CreditCardSaveViewModel { ClientId = clientId, CreditLimit = 50000m };
            var dummyUser = new UserReadDto(clientId, "Juan", "Pérez", "001", "juan@test.com", "juanp", "Cliente", false, DateTime.UtcNow); // IsActive = false

            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = dummyUser });

            var result = await _service.CreateAsync(vm, "admin-id");

            Assert.True(result.HasError);
            Assert.Equal("Solo se puede asignar tarjetas de crédito a clientes activos.", result.Error);
        }

        [Fact]
        public async Task CreateAsync_ShouldReturnError_WhenLimitIsZeroOrLess()
        {
            var clientId = Guid.NewGuid();
            var vm = new CreditCardSaveViewModel { ClientId = clientId, CreditLimit = 0m }; // Límite inválido
            var dummyUser = new UserReadDto(clientId, "Juan", "Pérez", "001", "juan@test.com", "juanp", "Cliente", true, DateTime.UtcNow);

            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = dummyUser });

            var result = await _service.CreateAsync(vm, "admin-id");

            Assert.True(result.HasError);
            Assert.Equal("El límite de crédito debe ser mayor que cero.", result.Error);
        }

        [Fact]
        public async Task CreateAsync_ShouldCreateCard_WhenValid()
        {
            var clientId = Guid.NewGuid();
            var vm = new CreditCardSaveViewModel { ClientId = clientId, CreditLimit = 50000m };
            var dummyUser = new UserReadDto(clientId, "Juan", "Pérez", "001", "juan@test.com", "juanp", "Cliente", true, DateTime.UtcNow);

            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = dummyUser });

            var result = await _service.CreateAsync(vm, "admin-id");

            Assert.False(result.HasError);
            _mockCardWriteRepo.Verify(r => r.CreateAsync(It.IsAny<CreditCard>()), Times.Once);
        }

        // ==========================================
        // PRUEBAS PARA: GetAllAsync
        // ==========================================

        [Fact]
        public async Task GetAllAsync_ShouldReturnCardsAndMapClientNames()
        {
            var clientId = Guid.NewGuid();
            var cards = new List<CreditCard> { new CreditCard { Id = Guid.NewGuid(), ClientId = clientId, Status = "Activa" } };

            _mockCardReadRepo.Setup(r => r.GetAllAsync(null)).ReturnsAsync(cards);
            _mockMapper.Setup(m => m.Map<CreditCardReadDto>(It.IsAny<CreditCard>())).Returns(new CreditCardReadDto());
            _mockMapper.Setup(m => m.Map<CreditCardViewModel>(It.IsAny<CreditCardReadDto>())).Returns(new CreditCardViewModel());

            var dummyUser = new UserReadDto(clientId, "Juan", "Pérez", "001", "juan@test.com", "juanp", "Cliente", true, DateTime.UtcNow);
            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = false, Data = dummyUser });

            var result = await _service.GetAllAsync("Activa", null);

            Assert.False(result.HasError);
            Assert.Single(result.Data);
            Assert.Equal("Juan Pérez", result.Data[0].ClientFullName);
        }

        [Fact]
        public async Task GetAllAsync_ShouldSetDefaultName_WhenClientNotFound()
        {
            var clientId = Guid.NewGuid();
            var cards = new List<CreditCard> { new CreditCard { Id = Guid.NewGuid(), ClientId = clientId, Status = "Activa" } };

            _mockCardReadRepo.Setup(r => r.GetAllAsync(null)).ReturnsAsync(cards);
            _mockMapper.Setup(m => m.Map<CreditCardReadDto>(It.IsAny<CreditCard>())).Returns(new CreditCardReadDto());
            _mockMapper.Setup(m => m.Map<CreditCardViewModel>(It.IsAny<CreditCardReadDto>())).Returns(new CreditCardViewModel());

            _mockUserQueriesService.Setup(s => s.GetByIdAsync(clientId))
                .ReturnsAsync(new ResponseDto<UserReadDto> { HasError = true }); // Identity falla

            var result = await _service.GetAllAsync(null, null);

            Assert.False(result.HasError);
            Assert.Equal("Cliente Desconocido", result.Data[0].ClientFullName);
        }

        // ==========================================
        // PRUEBAS PARA: UpdateLimitAsync
        // ==========================================

        [Fact]
        public async Task UpdateLimitAsync_ShouldReturnError_WhenCardNotFound()
        {
            var cardId = Guid.NewGuid();
            var vm = new CreditCardUpdateLimitViewModel { Id = cardId, CreditLimit = 60000m };

            _mockCardReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync((CreditCard)null);

            var result = await _service.UpdateLimitAsync(cardId, vm);

            Assert.True(result.HasError);
            Assert.Equal("La tarjeta seleccionada no existe.", result.Error);
        }

        [Fact]
        public async Task UpdateLimitAsync_ShouldReturnError_WhenCardIsCanceled()
        {
            var cardId = Guid.NewGuid();
            var card = new CreditCard { Id = cardId, Status = "Cancelada" }; // Cancelada
            var vm = new CreditCardUpdateLimitViewModel { Id = cardId, CreditLimit = 60000m };

            _mockCardReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(card);

            var result = await _service.UpdateLimitAsync(cardId, vm);

            Assert.True(result.HasError);
            Assert.Equal("No se puede modificar una tarjeta cancelada.", result.Error);
        }

        [Fact]
        public async Task UpdateLimitAsync_ShouldReturnError_WhenNewLimitIsLowerThanCurrentDebt()
        {
            var cardId = Guid.NewGuid();
            var card = new CreditCard { Id = cardId, Status = "Activa", CurrentDebt = 50000m };
            var vm = new CreditCardUpdateLimitViewModel { Id = cardId, CreditLimit = 40000m }; // Límite menor que la deuda

            _mockCardReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(card);

            var result = await _service.UpdateLimitAsync(cardId, vm);

            Assert.True(result.HasError);
            Assert.Equal("El límite de la tarjeta no puede ser inferior al monto adeudado actualmente.", result.Error);
        }

        [Fact]
        public async Task UpdateLimitAsync_ShouldUpdate_WhenValid()
        {
            var cardId = Guid.NewGuid();
            var card = new CreditCard
            {
                Id = cardId,
                CurrentDebt = 0, // No tiene deuda
                Status = "Activa",
                CardNumber = "1234567890123456", // <--- ¡ESTO ES VITAL!
                ClientId = Guid.NewGuid()
            };
            var vm = new CreditCardUpdateLimitViewModel { Id = cardId, CreditLimit = 70000m };

            _mockCardReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
            .ReturnsAsync(card);

            var result = await _service.UpdateLimitAsync(cardId, vm);

            Assert.False(result.HasError);
            // CORRECCIÓN: Se agrega <CreditCard> al tipo de la acción delegada
            _mockCardWriteRepo.Verify(r => r.UpdateAsync(cardId, It.IsAny<Action<CreditCard>>()), Times.Once);
        }

        // ==========================================
        // PRUEBAS PARA: CancelAsync
        // ==========================================

        [Fact]
        public async Task CancelAsync_ShouldReturnError_WhenCardHasDebt()
        {
            var cardId = Guid.NewGuid();
            var card = new CreditCard { Id = cardId, CurrentDebt = 1500m, Status = "Activa" };

            _mockCardReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(card);

            var result = await _service.CancelAsync(cardId);

            Assert.True(result.HasError);
            Assert.Contains("saldar la totalidad de la deuda", result.Error);
        }

        [Fact]
        public async Task CancelAsync_ShouldCancelCard_WhenNoDebt()
        {
            var cardId = Guid.NewGuid();
            var card = new CreditCard
            {
                Id = cardId,
                CurrentDebt = 0, // No tiene deuda
                Status = "Activa",
                CardNumber = "1234567890123456", // <--- ¡ESTO ES VITAL!
                ClientId = Guid.NewGuid()
            };

            _mockCardReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(card);

            var result = await _service.CancelAsync(cardId);

            Assert.False(result.HasError);
            // CORRECCIÓN: Se agrega <CreditCard> al tipo de la acción delegada
            _mockCardWriteRepo.Verify(r => r.UpdateAsync(cardId, It.IsAny<Action<CreditCard>>()), Times.Once);
        }
    }
}
