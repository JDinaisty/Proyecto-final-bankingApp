using MediatR;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.DTOs.Loan;

namespace ArtemisBankLogic.Features.Loans.Queries
{
    public class GetLoanByIdQuery : IRequest<ResponseDto<LoanDetailsReadDto>>
    {
        public string Id { get; set; } = string.Empty;
    }
}