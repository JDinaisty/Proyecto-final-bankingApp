using MediatR;
using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.Features.Loans.Queries
{
    public class GetAllLoansQuery : IRequest<ResponseDto<object>>
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string Status { get; set; } = "activos"; // Por defecto según el documento
        public string? Identification { get; set; }
    }
}