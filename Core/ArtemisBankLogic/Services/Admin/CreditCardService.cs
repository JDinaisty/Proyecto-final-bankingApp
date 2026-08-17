using Application.Interfaces.Generics;
using ArtemisBankLogic.DTOs.CreditCard;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.CreditCardVM;
using AutoMapper;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text;

namespace ArtemisBankLogic.Services.Admin
{
    public class CreditCardService : ICreditCardService
    {
        private readonly IGenericReadRepository<CreditCard> _cardReadRepo;
        private readonly IGenericWriteRepository<CreditCard> _cardWriteRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IMapper _mapper;
        private readonly ILogger<CreditCardService> _logger;

        public CreditCardService(
            IGenericReadRepository<CreditCard> cardReadRepo,
            IGenericWriteRepository<CreditCard> cardWriteRepo,
            IUserQueriesService userQueriesService,
            IMapper mapper,
            ILogger<CreditCardService> logger)
        {
            _cardReadRepo = cardReadRepo;
            _cardWriteRepo = cardWriteRepo;
            _userQueriesService = userQueriesService;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<ResponseDto<IReadOnlyList<CreditCardViewModel>>> GetAllAsync(string? statusFilter = null, string? identificationFilter = null)
        {
            try
            {
                var cards = await _cardReadRepo.GetAllAsync(null);

                if (!string.IsNullOrEmpty(statusFilter) && statusFilter != "Todas")
                    cards = cards.Where(c => c.Status == statusFilter).ToList();

                var vms = new List<CreditCardViewModel>();

                foreach (var card in cards.OrderByDescending(c => c.CreatedAt))
                {
                    // 1. Mapeo de Entidad -> DTO (Mapeamos la tarjeta individual de esta iteración)
                    var cardDto = _mapper.Map<CreditCardReadDto>(card);

                    // Llenar datos del cliente desde Identity usando IUserQueriesService
                    var clientResponse = await _userQueriesService.GetByIdAsync(card.ClientId);

                    // Si hay filtro por cédula y el cliente no coincide, omitimos esta tarjeta
                    if (!string.IsNullOrEmpty(identificationFilter) &&
                        (!clientResponse.HasError && clientResponse.Data?.Identification != identificationFilter))
                    {
                        continue;
                    }

                    // 2. Mapeo de DTO -> ViewModel
                    var vm = _mapper.Map<CreditCardViewModel>(cardDto);

                    if (!clientResponse.HasError && clientResponse.Data != null)
                    {
                        vm.ClientFullName = $"{clientResponse.Data.FirstName} {clientResponse.Data.LastName}";
                    }
                    else
                    {
                        vm.ClientFullName = "Cliente Desconocido";
                    }

                    vms.Add(vm);
                }

                return new ResponseDto<IReadOnlyList<CreditCardViewModel>> { HasError = false, Data = vms };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener las tarjetas de crédito.");
                return new ResponseDto<IReadOnlyList<CreditCardViewModel>> { HasError = true, Error = "Error interno al consultar las tarjetas." };
            }
        }

        public async Task<ResponseDto<CreditCardSaveViewModel>> CreateAsync(CreditCardSaveViewModel vm, string adminUserId)
        {
            try
            {
                if (!Guid.TryParse(vm.ClientId.ToString(), out var clientGuid))
                    return new ResponseDto<CreditCardSaveViewModel> { HasError = true, Error = "ID de cliente inválido." };

                var clientResponse = await _userQueriesService.GetByIdAsync(clientGuid);

                if (clientResponse.HasError || clientResponse.Data == null)
                    return new ResponseDto<CreditCardSaveViewModel> { HasError = true, Error = "El cliente no existe en el sistema." };

                if (!clientResponse.Data.IsActive)
                    return new ResponseDto<CreditCardSaveViewModel> { HasError = true, Error = "Solo se puede asignar tarjetas de crédito a clientes activos." };

                if (vm.CreditLimit <= 0)
                    return new ResponseDto<CreditCardSaveViewModel> { HasError = true, Error = "El límite de crédito debe ser mayor que cero." };

                string rawCvc = GenerateRandomCvc();
                string cardNumber = GenerateRandomCardNumber();

                var card = new CreditCard
                {
                    Id = Guid.NewGuid(),
                    ClientId = clientGuid,
                    CardNumber = cardNumber,
                    CreditLimit = vm.CreditLimit,
                    CurrentDebt = 0m,
                    ExpirationDate = DateTime.UtcNow.AddYears(3).ToString("MM/yy"),
                    CVCHash = HashCvc(rawCvc),
                    Status = "Activa",
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                await _cardWriteRepo.CreateAsync(card);

                _logger.LogInformation("Tarjeta de crédito terminada en {CardEnd} asignada al cliente {ClientId}. Límite: {Limit}. Admin: {AdminId}",
                    card.CardNumber.Substring(12), clientGuid, card.CreditLimit, adminUserId);

                return new ResponseDto<CreditCardSaveViewModel> { HasError = false, Data = vm };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear la tarjeta de crédito.");
                return new ResponseDto<CreditCardSaveViewModel> { HasError = true, Error = "Ocurrió un error inesperado al asignar la tarjeta." };
            }
        }

        public async Task<ResponseDto<CreditCardDetailsReadDto>> GetDetailsByIdAsync(Guid id)
        {
            try
            {
                var card = await _cardReadRepo.GetFirstOrDefaultAsync(c => c.Id == id, "Consumptions");
                if (card == null)
                    return new ResponseDto<CreditCardDetailsReadDto> { HasError = true, Error = "Tarjeta no encontrada." };

                var dto = _mapper.Map<CreditCardDetailsReadDto>(card);

                // Mapear el nombre del cliente consultando Identity
                var clientResponse = await _userQueriesService.GetByIdAsync(card.ClientId);
                if (!clientResponse.HasError && clientResponse.Data != null)
                {
                    // En un escenario real, CreditCardDetailsReadDto podría tener una propiedad ClientFullName
                    // dto.ClientFullName = $"{clientResponse.Data.FirstName} {clientResponse.Data.LastName}";
                }

                return new ResponseDto<CreditCardDetailsReadDto> { HasError = false, Data = dto };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener detalles de la tarjeta {Id}", id);
                return new ResponseDto<CreditCardDetailsReadDto> { HasError = true, Error = "Error interno al obtener los detalles." };
            }
        }

        public async Task<ResponseDto> UpdateLimitAsync(Guid id, CreditCardUpdateLimitViewModel vm)
        {
            try
            {
                var card = await _cardReadRepo.GetFirstOrDefaultAsync(c => c.Id == id);

                if (card == null)
                    return new ResponseDto { HasError = true, Error = "La tarjeta seleccionada no existe." };

                if (card.Status == "Cancelada")
                    return new ResponseDto { HasError = true, Error = "No se puede modificar una tarjeta cancelada." };

                if (vm.CreditLimit <= 0)
                    return new ResponseDto { HasError = true, Error = "El límite de la tarjeta debe ser mayor que cero." };

                if (vm.CreditLimit < card.CurrentDebt)
                    return new ResponseDto { HasError = true, Error = "El límite de la tarjeta no puede ser inferior al monto adeudado actualmente." };

                await _cardWriteRepo.UpdateAsync(card.Id, c => c.CreditLimit = vm.CreditLimit);

                _logger.LogInformation("Límite de la tarjeta {Id} actualizado a {Limit}", card.Id, vm.CreditLimit);
                return new ResponseDto { HasError = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar el límite de la tarjeta {Id}", id);
                return new ResponseDto { HasError = true, Error = "Error interno al actualizar la tarjeta." };
            }
        }

        public async Task<ResponseDto> CancelAsync(Guid id)
        {
            try
            {
                var card = await _cardReadRepo.GetFirstOrDefaultAsync(c => c.Id == id);
                if (card == null)
                    return new ResponseDto { HasError = true, Error = "La tarjeta seleccionada no existe." };

                if (card.CurrentDebt > 0)
                    return new ResponseDto { HasError = true, Error = "Para cancelar esta tarjeta, el cliente debe saldar la totalidad de la deuda pendiente." };

                await _cardWriteRepo.UpdateAsync(card.Id, c => c.Status = "Cancelada");
                _logger.LogInformation("Tarjeta de crédito {Id} cancelada exitosamente.", card.Id);
                return new ResponseDto { HasError = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cancelar la tarjeta {Id}", id);
                return new ResponseDto { HasError = true, Error = "Error interno al cancelar la tarjeta." };
            }
        }

        private string GenerateRandomCardNumber()
        {
            Random random = new Random();
            return string.Join("", Enumerable.Range(0, 16).Select(_ => random.Next(0, 10).ToString()));
        }

        private string GenerateRandomCvc()
        {
            Random random = new Random();
            return random.Next(100, 999).ToString();
        }

        private string HashCvc(string cvc)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(cvc));
                StringBuilder builder = new StringBuilder();
                foreach (byte b in bytes) builder.Append(b.ToString("x2"));
                return builder.ToString();
            }
        }
    }
}