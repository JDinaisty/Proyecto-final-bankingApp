using Application.Interfaces.Generics;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Client;
using ArtemisBankLogic.ViewModels.BeneficiaryVM;
using AutoMapper;
using Core.Application.DTOs.Beneficiaries;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace ArtemisBankLogic.Services.Client
{
    public class BeneficiaryService : IBeneficiaryService
    {
        private readonly IGenericReadRepository<Beneficiary> _beneficiaryReadRepo;
        private readonly IGenericWriteRepository<Beneficiary> _beneficiaryWriteRepo;
        private readonly IGenericReadRepository<SavingsAccount> _accountReadRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IMapper _mapper;
        private readonly ILogger<BeneficiaryService> _logger;

        public BeneficiaryService(
            IGenericReadRepository<Beneficiary> beneficiaryReadRepo,
            IGenericWriteRepository<Beneficiary> beneficiaryWriteRepo,
            IGenericReadRepository<SavingsAccount> accountReadRepo,
            IUserQueriesService userQueriesService,
            IMapper mapper,
            ILogger<BeneficiaryService> logger)
        {
            _beneficiaryReadRepo = beneficiaryReadRepo;
            _beneficiaryWriteRepo = beneficiaryWriteRepo;
            _accountReadRepo = accountReadRepo;
            _userQueriesService = userQueriesService;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<ResponseDto<IReadOnlyList<BeneficiaryViewModel>>> GetAllByClientIdAsync(string clientId)
        {
            try
            {
                if (!Guid.TryParse(clientId, out var clientGuid))
                    return new ResponseDto<IReadOnlyList<BeneficiaryViewModel>> { HasError = true, Error = "Client ID inválido." };

                var beneficiaries = await _beneficiaryReadRepo.GetAllAsync(b => b.ClientId == clientGuid);
                var dtos = _mapper.Map<List<BeneficiaryReadDto>>(beneficiaries);
                var vms = _mapper.Map<List<BeneficiaryViewModel>>(dtos);

                return new ResponseDto<IReadOnlyList<BeneficiaryViewModel>> { HasError = false, Data = vms };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener beneficiarios para el cliente {ClientId}", clientId);
                return new ResponseDto<IReadOnlyList<BeneficiaryViewModel>> { HasError = true, Error = "Error interno al obtener los beneficiarios." };
            }
        }

        public async Task<ResponseDto<BeneficiaryViewModel>> CreateAsync(BeneficiarySaveViewModel vm, string clientId)
        {
            try
            {
                if (!Guid.TryParse(clientId, out var clientGuid))
                    return new ResponseDto<BeneficiaryViewModel> { HasError = true, Error = "Client ID inválido." };

                var account = await _accountReadRepo.GetFirstOrDefaultAsync(a => a.AccountNumber == vm.AccountNumber);

                if (account == null)
                    return new ResponseDto<BeneficiaryViewModel> { HasError = true, Error = "El número de cuenta ingresado no corresponde a una cuenta válida." };

                if (account.Status != "Activa")
                    return new ResponseDto<BeneficiaryViewModel> { HasError = true, Error = "No puede agregar una cuenta cancelada como beneficiario." };

                if (account.ClientId == clientGuid)
                    return new ResponseDto<BeneficiaryViewModel> { HasError = true, Error = "No puede agregar una cuenta propia como beneficiario. Utilice la opción Transferencia para mover fondos entre sus cuentas." };

                var existingBeneficiary = await _beneficiaryReadRepo.GetFirstOrDefaultAsync(b => b.ClientId == clientGuid && b.AccountNumber == vm.AccountNumber);
                if (existingBeneficiary != null)
                    return new ResponseDto<BeneficiaryViewModel> { HasError = true, Error = "Esta cuenta ya se encuentra registrada como beneficiario." };

                var accountOwnerResponse = await _userQueriesService.GetByIdAsync(account.ClientId);
                if (accountOwnerResponse.HasError || accountOwnerResponse.Data == null)
                    return new ResponseDto<BeneficiaryViewModel> { HasError = true, Error = "No se pudieron obtener los datos del titular de la cuenta destino." };

                var beneficiary = new Beneficiary
                {
                    Id = Guid.NewGuid(),
                    ClientId = clientGuid,
                    AccountNumber = account.AccountNumber,
                    FirstName = accountOwnerResponse.Data.FirstName,
                    LastName = accountOwnerResponse.Data.LastName,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                await _beneficiaryWriteRepo.CreateAsync(beneficiary);

                _logger.LogInformation("Beneficiario agregado exitosamente. Cuenta: {AccountId} añadida por el cliente {ClientId}.",
                    vm.AccountNumber, clientId);

                return new ResponseDto<BeneficiaryViewModel> { HasError = false, Data = _mapper.Map<BeneficiaryViewModel>(beneficiary) };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error interno al crear el beneficiario {AccountNumber} para el cliente {ClientId}.", vm.AccountNumber, clientId);
                return new ResponseDto<BeneficiaryViewModel> { HasError = true, Error = "Error interno al procesar la solicitud para crear un beneficiario." };
            }
        }

        public async Task<ResponseDto> DeleteAsync(Guid id, string clientId)
        {
            try
            {
                if (!Guid.TryParse(clientId, out var clientGuid))
                    return new ResponseDto { HasError = true, Error = "Client ID inválido." };

                var beneficiary = await _beneficiaryReadRepo.GetFirstOrDefaultAsync(b => b.Id == id && b.ClientId == clientGuid);
                if (beneficiary == null)
                    return new ResponseDto { HasError = true, Error = "Beneficiario no encontrado o no pertenece a este cliente." };

                await _beneficiaryWriteRepo.DeleteAsync(beneficiary.Id);

                _logger.LogInformation("Beneficiario eliminado exitosamente. BeneficiarioId: {BeneficiaryId} eliminado por el cliente {ClientId}.",
                    id, clientId);

                return new ResponseDto { HasError = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error interno al eliminar el beneficiario {BeneficiaryId} del cliente {ClientId}.", id, clientId);
                return new ResponseDto { HasError = true, Error = "Error interno al eliminar el beneficiario." };
            }
        }
    }
}