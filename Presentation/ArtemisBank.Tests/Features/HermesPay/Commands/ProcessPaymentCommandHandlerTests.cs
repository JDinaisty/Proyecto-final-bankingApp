using Xunit;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq.Expressions; // <- AGREGADO PARA ARREGLAR EL ERROR CS0854
using System.Threading;
using System.Threading.Tasks;
using ArtemisBankLogic.Features.HermesPay.Commands;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using Application.Interfaces.Services;
using Application.DTOs;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text;

namespace ArtemisBank.Tests.Features.HermesPay.Commands
{
    public class ProcessPaymentCommandHandlerTests
    {
        // 1. Declarar los Mocks (Los dobles de riesgo de tus repositorios reales)
        private readonly Mock<IGenericReadRepository<Commerce>> _mockCommerceReadRepo;
        private readonly Mock<IGenericReadRepository<CreditCard>> _mockCardReadRepo;
        private readonly Mock<IGenericWriteRepository<CreditCard>> _mockCardWriteRepo;
        private readonly Mock<IGenericReadRepository<SavingsAccount>> _mockSavingsReadRepo;
        private readonly Mock<IGenericWriteRepository<SavingsAccount>> _mockSavingsWriteRepo;
        private readonly Mock<IGenericWriteRepository<Transaction>> _mockTransactionWriteRepo;
        private readonly Mock<IGenericWriteRepository<Consumption>> _mockConsumptionWriteRepo;
        private readonly Mock<IEmailService> _mockEmailService;
        private readonly Mock<ILogger<ProcessPaymentCommandHandler>> _mockLogger;

        // El Handler real que vamos a probar
        private readonly ProcessPaymentCommandHandler _handler;

        public ProcessPaymentCommandHandlerTests()
        {
            // 2. Inicializar los Mocks en el constructor
            _mockCommerceReadRepo = new Mock<IGenericReadRepository<Commerce>>();
            _mockCardReadRepo = new Mock<IGenericReadRepository<CreditCard>>();
            _mockCardWriteRepo = new Mock<IGenericWriteRepository<CreditCard>>();
            _mockSavingsReadRepo = new Mock<IGenericReadRepository<SavingsAccount>>();
            _mockSavingsWriteRepo = new Mock<IGenericWriteRepository<SavingsAccount>>();
            _mockTransactionWriteRepo = new Mock<IGenericWriteRepository<Transaction>>();
            _mockConsumptionWriteRepo = new Mock<IGenericWriteRepository<Consumption>>();
            _mockEmailService = new Mock<IEmailService>();
            _mockLogger = new Mock<ILogger<ProcessPaymentCommandHandler>>();

            // 3. Inyectar los Mocks en el Handler real
            _handler = new ProcessPaymentCommandHandler(
                _mockCommerceReadRepo.Object,
                _mockCardReadRepo.Object,
                _mockCardWriteRepo.Object,
                _mockSavingsReadRepo.Object,
                _mockSavingsWriteRepo.Object,
                _mockTransactionWriteRepo.Object,
                _mockLogger.Object,
                _mockConsumptionWriteRepo.Object,
                _mockEmailService.Object
            );
        }

        // PRUEBA 1: CAMINO FELIZ (Todo válido)
        [Fact]
        public async Task Handle_ShouldProcessPayment_WhenAllDataIsValid()
        {
            // --- ARRANGE (Preparar) ---
            var commerceId = Guid.NewGuid();
            var command = new ProcessPaymentCommand
            {
                UrlCommerceId = commerceId,
                UserRole = "Administrador",
                CardNumber = "1234567812345678",
                MonthExpirationCard = "12",
                YearExpirationCard = "2030", // Fecha en el futuro para que no falle por vencida
                Cvc = "123",
                TransactionAmount = 500
            };

            // Simulamos que la base de datos devuelve un Comercio Activo
            var commerce = new Commerce { Id = commerceId, IsActive = true, Name = "Tienda Prueba" };

            // FIX CS0854: Usamos It.IsAny para indicar a Moq qué hacer con los parámetros opcionales
            _mockCommerceReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Commerce, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Commerce> { commerce });

            // Simulamos que la base de datos devuelve una Cuenta Principal Activa
            var savingsAccount = new SavingsAccount { Id = Guid.NewGuid(), Type = "Principal", Status = "Activa", AccountNumber = "123456789", Balance = 0 };

            // FIX CS0854 aplicado aquí también
            _mockSavingsReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<SavingsAccount, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<SavingsAccount> { savingsAccount });

            // Simulamos que la base de datos devuelve una Tarjeta válida y con fondos
            var card = new CreditCard
            {
                Id = Guid.NewGuid(),
                CardNumber = command.CardNumber,
                Status = "Activa",
                CVCHash = HashCvcSha256("123"), // Hasheamos el "123" para que coincida con el Request
                CreditLimit = 5000,
                CurrentDebt = 1000 // Tiene 4000 disponibles, el pago es de 500, así que pasa.
            };

            // FIX CS0854 aplicado aquí también
            _mockCardReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<CreditCard, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<CreditCard> { card });

            // --- ACT (Ejecutar) ---
            var response = await _handler.Handle(command, CancellationToken.None);

            // --- ASSERT (Verificar) ---
            Assert.False(response.HasError); // Verificamos que NO haya error

            // Verificamos que el repositorio de transacciones fue llamado exactamente 1 vez para crear el crédito
            _mockTransactionWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Transaction>()), Times.Once);

            // Verificamos que el consumo aprobado fue guardado
            _mockConsumptionWriteRepo.Verify(r => r.CreateAsync(It.IsAny<Consumption>()), Times.Once);

            // Verificamos que el servicio de correos fue llamado (2 veces: al cliente y al comercio)
            _mockEmailService.Verify(e => e.SendAsync(It.IsAny<EmailRequestDto>()), Times.Exactly(2));
        }

        // PRUEBA 2: CAMINO TRISTE (Comercio no existe)
        [Fact]
        public async Task Handle_ShouldReturnError_WhenCommerceDoesNotExist()
        {
            // --- ARRANGE (Preparar) ---
            var command = new ProcessPaymentCommand
            {
                UrlCommerceId = Guid.NewGuid(),
                UserRole = "Administrador"
            };

            // Simulamos que la base de datos devuelve una lista vacía (no hay comercios)
            // FIX CS0854 aplicado aquí también
            _mockCommerceReadRepo.Setup(r => r.GetAllAsync(It.IsAny<Expression<Func<Commerce, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(new List<Commerce>());

            // --- ACT (Ejecutar) ---
            var response = await _handler.Handle(command, CancellationToken.None);

            // --- ASSERT (Verificar) ---
            Assert.True(response.HasError); // Verificamos que SÍ haya dado error
            Assert.Equal("NOT_FOUND", response.Error); // Verificamos que el error sea exactamente el esperado
        }

        // Método auxiliar para hashear el CVC en la prueba (igual que en tu Handler)
        private string HashCvcSha256(string cvc)
        {
            using (SHA256 sha256Hash = SHA256.Create())
            {
                byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(cvc));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }
    }
}