using MediatR;
using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.Features.SavingsAccounts.Queries
{
    public class GetAllSavingsAccountsQuery : IRequest<ResponseDto<object>>
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Identification { get; set; }
        public string Status { get; set; } = "activa"; // Valor por defecto según el documento
        public string Type { get; set; } = "todas";    // Valor por defecto según el documento
    }
}