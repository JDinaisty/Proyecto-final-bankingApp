using MediatR;
using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.Features.SavingsAccounts.Queries
{
    public class GetAccountTransactionsQuery : IRequest<ResponseDto<object>>
    {
        public string AccountNumber { get; set; } = string.Empty;
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}