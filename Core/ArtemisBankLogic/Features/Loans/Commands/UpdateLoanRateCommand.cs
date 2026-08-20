using MediatR;
using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.Features.Loans.Commands
{
    public class UpdateLoanRateCommand : IRequest<ResponseDto>
    {
        public string Id { get; set; } = string.Empty;
        public decimal AnnualInterestRate { get; set; }
    }
}