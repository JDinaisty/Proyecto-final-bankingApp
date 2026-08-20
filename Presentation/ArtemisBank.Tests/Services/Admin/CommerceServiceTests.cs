using Application.Interfaces.Generics;
using ArtemisBankLogic.DTOs.Commerce;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Services.Admin;
using AutoMapper;
using Core.Application.DTOs.User;
using Core.Application.Interfaces.Identiti;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Xunit;

namespace ArtemisBank.Tests.Services.Admin
{
    public class CommerceServiceTests
    {
        private readonly Mock<IGenericReadRepository<Commerce>> _mockCommerceReadRepo;
        private readonly Mock<IGenericWriteRepository<Commerce>> _mockCommerceWriteRepo;
        private readonly Mock<IUserQueriesService> _mockUserQueriesService;
        private readonly Mock<IUserStatusService> _mockUserStatusService;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<ILogger<CommerceService>> _mockLogger;

        private readonly CommerceService _service;

        public CommerceServiceTests()
        {
            _mockCommerceReadRepo = new Mock<IGenericReadRepository<Commerce>>();
            _mockCommerceWriteRepo = new Mock<IGenericWriteRepository<Commerce>>();
            _mockUserQueriesService = new Mock<IUserQueriesService>();
            _mockUserStatusService = new Mock<IUserStatusService>();
            _mockMapper = new Mock<IMapper>();
            _mockLogger = new Mock<ILogger<CommerceService>>();

            _service = new CommerceService(
                _mockCommerceReadRepo.Object,
                _mockCommerceWriteRepo.Object,
                _mockUserQueriesService.Object,
                _mockUserStatusService.Object,
                _mockMapper.Object,
                _mockLogger.Object
            );
        }

        // ==========================================
        // PRUEBAS PARA: CreateAsync
        // ==========================================

        [Fact]
        public async Task CreateAsync_ShouldReturnError_WhenRncExists()
        {
            var dto = new CommerceWriteDto { Name = "Tienda", RNC = "101999999", Email = "test@mail.com" };
            var existingCommerces = new List<Commerce> { new Commerce { RNC = "101999999" } };

            _mockCommerceReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Commerce, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<Commerce>)existingCommerces);

            var result = await _service.CreateAsync(dto);

            Assert.True(result.HasError);
            Assert.Equal("Ya existe un comercio registrado con el mismo RNC.", result.Error);
        }

        [Fact]
        public async Task CreateAsync_ShouldReturnError_WhenEmailExists()
        {
            var dto = new CommerceWriteDto { Name = "Tienda", RNC = "102888888", Email = "duplicado@mail.com" };
            var existingCommerces = new List<Commerce> { new Commerce { RNC = "101999999", Email = "duplicado@mail.com" } };

            _mockCommerceReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Commerce, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<Commerce>)existingCommerces);

            var result = await _service.CreateAsync(dto);

            Assert.True(result.HasError);
            Assert.Equal("Ya existe un comercio registrado con este correo electrónico.", result.Error);
        }

        [Fact]
        public async Task CreateAsync_ShouldCreateCommerce_WhenValid()
        {
            var dto = new CommerceWriteDto { Name = "Tienda Nueva", RNC = "102888888", Email = "nueva@mail.com" };

            _mockCommerceReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Commerce, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<Commerce>)new List<Commerce>());
            _mockMapper.Setup(m => m.Map<CommerceDto>(It.IsAny<Commerce>())).Returns(new CommerceDto { Name = dto.Name });

            var result = await _service.CreateAsync(dto);

            Assert.False(result.HasError);
            _mockCommerceWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Commerce>()), Times.Once);
        }

        // ==========================================
        // PRUEBAS PARA: GetAllAsync
        // ==========================================

        [Fact]
        public async Task GetAllAsync_ShouldFilterByStatusAndMapAssociatedUsers()
        {
            var commerceId = Guid.NewGuid();
            var commerces = new List<Commerce> { new Commerce { Id = commerceId, IsActive = true, CreatedAt = DateTime.UtcNow } };
            var dtos = new List<CommerceDto> { new CommerceDto { Id = commerceId.ToString(), Name = "Tienda Activa" } };

            _mockCommerceReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Commerce, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<Commerce>)commerces);
            _mockMapper.Setup(m => m.Map<List<CommerceDto>>(It.IsAny<IOrderedEnumerable<Commerce>>())).Returns(dtos);

            var userDto = new UserReadDto(commerceId, "comm01", "Comercio", "Test", "123", "c@test.com", "Comercio", true, DateTime.UtcNow);
            var usersResponse = new ResponseDto<List<UserReadDto>> { HasError = false, Error = string.Empty, Data = new List<UserReadDto> { userDto } };

            // Ajusta este Setup si IUserQueriesService tiene parámetros distintos
            _mockUserQueriesService.Setup(s => s.GetAllAsync(null)).ReturnsAsync(usersResponse);

            var result = await _service.GetAllAsync("activo");

            Assert.False(result.HasError);
            Assert.Single(result.Data);
            Assert.True(result.Data[0].HasAssociatedUser);
        }

        // ==========================================
        // PRUEBAS PARA: GetByIdAsync
        // ==========================================

        [Fact]
        public async Task GetByIdAsync_ShouldReturnError_WhenCommerceDoesNotExist()
        {
            _mockCommerceReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<Commerce, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync((Commerce?)null);

            var result = await _service.GetByIdAsync(Guid.NewGuid().ToString());

            Assert.True(result.HasError);
            Assert.Equal("El comercio indicado no existe.", result.Error);
        }

        [Fact]
        public async Task GetByIdAsync_ShouldReturnCommerceWithAssociatedUser_WhenExists()
        {
            var commerceId = Guid.NewGuid();
            var commerce = new Commerce { Id = commerceId, Name = "Tienda" };
            var dto = new CommerceDto { Id = commerceId.ToString(), Name = "Tienda" };

            _mockCommerceReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<Commerce, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(commerce);
            _mockMapper.Setup(m => m.Map<CommerceDto>(commerce)).Returns(dto);

            var userDto = new UserReadDto(commerceId, "comm01", "Comercio", "Test", "123", "c@test.com", "Comercio", true, DateTime.UtcNow);
            var usersResponse = new ResponseDto<List<UserReadDto>> { HasError = false, Error = string.Empty, Data = new List<UserReadDto> { userDto } };

            _mockUserQueriesService.Setup(s => s.GetAllAsync(null)).ReturnsAsync(usersResponse);

            var result = await _service.GetByIdAsync(commerceId.ToString());

            Assert.False(result.HasError);
            Assert.True(result.Data.HasAssociatedUser);
        }

        // ==========================================
        // PRUEBAS PARA: UpdateAsync
        // ==========================================

        [Fact]
        public async Task UpdateAsync_ShouldReturnError_WhenCommerceNotFound()
        {
            _mockCommerceReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Commerce, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<Commerce>)new List<Commerce>());

            var result = await _service.UpdateAsync(Guid.NewGuid().ToString(), new CommerceWriteDto());

            Assert.True(result.HasError);
            Assert.Equal("El comercio indicado no existe.", result.Error);
        }

        [Fact]
        public async Task UpdateAsync_ShouldReturnError_WhenRncBelongsToAnotherCommerce()
        {
            var allCommerces = new List<Commerce>
            {
                new Commerce { Id = Guid.NewGuid(), RNC = "111111111", Email = "target@mail.com" },
                new Commerce { Id = Guid.NewGuid(), RNC = "222222222", Email = "another@mail.com" }
            };

            _mockCommerceReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Commerce, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<Commerce>)allCommerces);

            var dto = new CommerceWriteDto { RNC = "222222222", Email = "target@mail.com" };
            var result = await _service.UpdateAsync(allCommerces[0].Id.ToString(), dto);

            Assert.True(result.HasError);
            Assert.Equal("El RNC pertenece a otro comercio.", result.Error);
        }

        [Fact]
        public async Task UpdateAsync_ShouldReturnError_WhenEmailBelongsToAnotherCommerce()
        {
            var allCommerces = new List<Commerce>
            {
                new Commerce { Id = Guid.NewGuid(), RNC = "111111111", Email = "target@mail.com" },
                new Commerce { Id = Guid.NewGuid(), RNC = "222222222", Email = "another@mail.com" }
            };

            _mockCommerceReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Commerce, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<Commerce>)allCommerces);

            var dto = new CommerceWriteDto { RNC = "111111111", Email = "another@mail.com" };
            var result = await _service.UpdateAsync(allCommerces[0].Id.ToString(), dto);

            Assert.True(result.HasError);
            Assert.Equal("El correo electrónico pertenece a otro comercio.", result.Error);
        }

        [Fact]
        public async Task UpdateAsync_ShouldUpdate_WhenDataIsValid()
        {
            var idTarget = Guid.NewGuid();
            var allCommerces = new List<Commerce> { new Commerce { Id = idTarget, RNC = "111111111", Email = "target@mail.com" } };

            _mockCommerceReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Commerce, bool>>?>(), It.IsAny<string[]>()))
                .ReturnsAsync((IReadOnlyList<Commerce>)allCommerces);

            var dto = new CommerceWriteDto { Name = "Nuevo Nombre", RNC = "111111111", Email = "target@mail.com" };
            var result = await _service.UpdateAsync(idTarget.ToString(), dto);

            Assert.False(result.HasError);
            _mockCommerceWriteRepo.Verify(r => r.UpdateAsync(idTarget, It.IsAny<Action<Commerce>>()), Times.Once);
        }

        // ==========================================
        // PRUEBAS PARA: ToggleStatusAsync
        // ==========================================

        [Fact]
        public async Task ToggleStatusAsync_ShouldReturnError_WhenCommerceDoesNotExist()
        {
            _mockCommerceReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<Commerce, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync((Commerce?)null);

            var result = await _service.ToggleStatusAsync(Guid.NewGuid().ToString(), false);

            Assert.True(result.HasError);
            Assert.Equal("El comercio indicado no existe.", result.Error);
        }

        [Fact]
        public async Task ToggleStatusAsync_ShouldDeactivateAssociatedUsers_WhenCommerceIsDeactivated()
        {
            var commerceId = Guid.NewGuid();
            var commerce = new Commerce { Id = commerceId, IsActive = true };

            _mockCommerceReadRepo.Setup(r => r.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<Commerce, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(commerce);

            // CORRECCIÓN DEFINITIVA: Aseguramos el tipado correcto y mapeamos el ID del usuario al del comercio usando parámetros nombrados
            var userDto = new UserReadDto(
                id: commerceId, // Mapeamos el ID para asegurar la vinculación lógica del servicio
                UserName: "comm01",
                FirstName: "Comercio",
                LastName: "Test",
                Identification: "123",
                Email: "c@test.com",
                Role: "Comercio",
                IsActive: true,
                CreatedAt: DateTime.UtcNow
            );

            var dataList = new List<UserReadDto> { userDto };
            var usersResponse = new ResponseDto<List<UserReadDto>> { HasError = false, Data = dataList };

            _mockUserQueriesService.Setup(s => s.GetAllAsync(null)).ReturnsAsync(usersResponse);
            _mockUserStatusService.Setup(s => s.DesactivateAsync(commerceId)).ReturnsAsync(new ResponseDto { HasError = false });

            var result = await _service.ToggleStatusAsync(commerceId.ToString(), false);

            Assert.False(result.HasError);
            _mockUserStatusService.Verify(s => s.DesactivateAsync(commerceId), Times.Once);
        }

    }
}