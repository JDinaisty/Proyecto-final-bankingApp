using Application.Interfaces.Generics;
using ArtemisBankLogic.DTOs.Commerce;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using AutoMapper;
using Core.Application.Interfaces.Identiti;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace ArtemisBankLogic.Services.Admin
{
    public class CommerceService : ICommerceService
    {
        private readonly IGenericReadRepository<Commerce> _commerceReadRepo;
        private readonly IGenericWriteRepository<Commerce> _commerceWriteRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IUserStatusService _userStatusService;
        private readonly IMapper _mapper;
        private readonly ILogger<CommerceService> _logger;

        public CommerceService(
            IGenericReadRepository<Commerce> commerceReadRepo,
            IGenericWriteRepository<Commerce> commerceWriteRepo,
            IUserQueriesService userQueriesService,
            IUserStatusService userStatusService,
            IMapper mapper,
            ILogger<CommerceService> logger)
        {
            _commerceReadRepo = commerceReadRepo;
            _commerceWriteRepo = commerceWriteRepo;
            _userQueriesService = userQueriesService;
            _userStatusService = userStatusService;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<ResponseDto<IReadOnlyList<CommerceDto>>> GetAllAsync(string? status)
        {
            try
            {
                var commerces = await _commerceReadRepo.GetAllAsync();

                if (!string.IsNullOrEmpty(status) && status != "Todos")
                {
                    bool isActive = status.ToLower() == "activo";
                    commerces = commerces.Where(c => c.IsActive == isActive).ToList();
                }

                var dtos = _mapper.Map<List<CommerceDto>>(commerces.OrderByDescending(c => c.CreatedAt));

                // Llenar HasAssociatedUser
                var allUsersResponse = await _userQueriesService.GetAllAsync(null);
                var commerceUsers = allUsersResponse.Data?.Where(u => u.Role == "Comercio").ToList();

                foreach (var dto in dtos)
                {
                    dto.HasAssociatedUser = commerceUsers?.Any(u => u.id == Guid.Parse(dto.Id)) ?? false;
                }

                return new ResponseDto<IReadOnlyList<CommerceDto>> { HasError = false, Data = dtos };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener comercios.");
                return new ResponseDto<IReadOnlyList<CommerceDto>> { HasError = true, Error = "Error interno al consultar comercios." };
            }
        }

        public async Task<ResponseDto<CommerceDto>> GetByIdAsync(string id)
        {
            try
            {
                var commerce = await _commerceReadRepo.GetFirstOrDefaultAsync(a => a.Id.ToString() == id);
                if (commerce == null)
                    return new ResponseDto<CommerceDto> { HasError = true, Error = "El comercio indicado no existe." };

                var dto = _mapper.Map<CommerceDto>(commerce);

                // Buscar usuario asociado
                var allUsersResponse = await _userQueriesService.GetAllAsync(null);
                var associatedUser = allUsersResponse.Data?.FirstOrDefault(u => u.Role == "Comercio" && u.id.ToString() == id);

                dto.AssociatedUser = associatedUser;
                dto.HasAssociatedUser = associatedUser != null;

                return new ResponseDto<CommerceDto> { HasError = false, Data = dto };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el comercio {Id}", id);
                return new ResponseDto<CommerceDto> { HasError = true, Error = "Error interno al consultar el comercio." };
            }
        }

        public async Task<ResponseDto<CommerceDto>> CreateAsync(CommerceWriteDto dto)
        {
            try
            {
                var allCommerces = await _commerceReadRepo.GetAllAsync();

                if (allCommerces.Any(c => c.RNC == dto.RNC))
                    return new ResponseDto<CommerceDto> { HasError = true, Error = "Ya existe un comercio registrado con el mismo RNC." };

                if (allCommerces.Any(c => c.Email.ToLower() == dto.Email.ToLower()))
                    return new ResponseDto<CommerceDto> { HasError = true, Error = "Ya existe un comercio registrado con este correo electrónico." };

                var commerce = new Commerce
                {
                    Name = dto.Name,
                    Description = dto.Description,
                    Email = dto.Email,
                    PhoneNumber = dto.PhoneNumber,
                    RNC = dto.RNC,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                await _commerceWriteRepo.CreateAsync(commerce);

                return new ResponseDto<CommerceDto> { HasError = false, Data = _mapper.Map<CommerceDto>(commerce) };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear comercio.");
                return new ResponseDto<CommerceDto> { HasError = true, Error = "Ocurrió un error al crear el comercio." };
            }
        }

        public async Task<ResponseDto> UpdateAsync(string id, CommerceWriteDto dto)
        {
            try
            {
                var allCommerces = await _commerceReadRepo.GetAllAsync();
                var commerce = allCommerces.FirstOrDefault(c => c.Id.ToString() == id.ToLower());

                if (commerce == null)
                    return new ResponseDto { HasError = true, Error = "El comercio indicado no existe." };

                if (allCommerces.Any(c => c.RNC == dto.RNC && c.Id.ToString() != id))
                    return new ResponseDto { HasError = true, Error = "El RNC pertenece a otro comercio." };

                if (allCommerces.Any(c => c.Email.ToLower() == dto.Email.ToLower() && c.Id.ToString() != id))
                    return new ResponseDto { HasError = true, Error = "El correo electrónico pertenece a otro comercio." };

                await _commerceWriteRepo.UpdateAsync(Guid.Parse(id), c =>
                {
                    c.Name = dto.Name;
                    c.Description = dto.Description;
                    c.Email = dto.Email;
                    c.PhoneNumber = dto.PhoneNumber;
                    c.RNC = dto.RNC;
                });

                return new ResponseDto { HasError = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar comercio {Id}", id);
                return new ResponseDto { HasError = true, Error = "Ocurrió un error al actualizar el comercio." };
            }
        }

        public async Task<ResponseDto> ToggleStatusAsync(string id, bool status)
        {
            try
            {
                var commerce = await _commerceReadRepo.GetFirstOrDefaultAsync(a => a.Id.ToString() == id);
                if (commerce == null)
                    return new ResponseDto { HasError = true, Error = "El comercio indicado no existe." };

                await _commerceWriteRepo.UpdateAsync(Guid.Parse(id), c => c.IsActive = status);

                // REGLA: Si status es false, el comercio debe quedar inactivo, y sus usuarios asociados también.
                if (!status)
                {
                    var allUsersResponse = await _userQueriesService.GetAllAsync(null);
                    var associatedUser = allUsersResponse.Data?.FirstOrDefault(u => u.Role == "Comercio" && u.id.ToString() == id);

                    if (associatedUser != null && associatedUser.IsActive)
                    {
                        await _userStatusService.DesactivateAsync(associatedUser.id);
                    }
                }
                // Si es true (Reactivar), los usuarios NO deben activarse automáticamente, lo cual ya se cumple al no hacer nada aquí.

                return new ResponseDto { HasError = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cambiar estado del comercio {Id}", id);
                return new ResponseDto { HasError = true, Error = "Ocurrió un error al modificar el estado del comercio." };
            }
        }
    }
}