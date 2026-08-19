using MediatR;
using ArtemisBankLogic.DTOs.General;
using System;

namespace ArtemisBankLogic.Features.SavingsAccounts.Commands
{
    // CAMBIO: Ahora implementa ResponseDto<object> para poder devolver la "Data"
    public class CreateSecondaryAccountCommand : IRequest<ResponseDto<object>>
    {
        public Guid ClientId { get; set; }
        public decimal InitialBalance { get; set; }
        public string AdminUserId { get; set; } = string.Empty;
    }

    public class CancelSecondaryAccountCommand : IRequest<ResponseDto>
    {
        public string AccountNumber { get; set; } = string.Empty;
    }
}