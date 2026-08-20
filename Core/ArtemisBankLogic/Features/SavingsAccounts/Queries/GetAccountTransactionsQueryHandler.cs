using MediatR;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using ArtemisBankLogic.DTOs.General;
using Core.Application.Interfaces.Identity;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Features.SavingsAccounts.Queries
{
    public class GetAccountTransactionsQueryHandler : IRequestHandler<GetAccountTransactionsQuery, ResponseDto<object>>
    {
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IUserQueriesService _userQueriesService;

        public GetAccountTransactionsQueryHandler(
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IUserQueriesService userQueriesService)
        {
            _savingsReadRepo = savingsReadRepo;
            _userQueriesService = userQueriesService;
        }

        public async Task<ResponseDto<object>> Handle(GetAccountTransactionsQuery request, CancellationToken cancellationToken)
        {
            var response = new ResponseDto<object> { HasError = false };

            if (request.Page <= 0 || request.PageSize <= 0)
            {
                response.HasError = true;
                response.Error = "Los parámetros de paginación deben ser mayores que cero.";
                return response;
            }

            int pageSize = request.PageSize > 20 ? 20 : request.PageSize;

            // Asegúrate que tu repositorio genérico esté incluyendo el Include(a => a.Transactions)
            var allAccounts = await _savingsReadRepo.GetAllAsync(null, "Transactions");
            var account = allAccounts.FirstOrDefault(a => a.AccountNumber == request.AccountNumber);

            if (account == null)
            {
                response.HasError = true;
                response.Error = "NOT_FOUND";
                return response;
            }

            var userResponse = await _userQueriesService.GetByIdAsync(account.ClientId);
            var user = userResponse?.Data;
            string fullName = user != null ? $"{user.FirstName} {user.LastName}" : "Desconocido";

            // Ordenar transacciones de más reciente a más antigua
            var sortedTransactions = account.Transactions?.OrderByDescending(t => t.TransactionDate).ToList() ?? new List<Transaction>();

            int totalRecords = sortedTransactions.Count;
            int totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);
            var pagedTransactions = sortedTransactions.Skip((request.Page - 1) * pageSize).Take(pageSize).ToList();

            var mappedTransactions = pagedTransactions.Select(t => new
            {
                id = t.Id.ToString(),
                date = t.TransactionDate.ToString("yyyy-MM-ddTHH:mm:ss"), // Formato ISO 8601
                amount = t.Amount,
                transactionType = t.TransactionType,
                origin = t.Origin,
                beneficiary = t.Beneficiary,
                status = t.Status
            }).ToList();

            response.Data = new
            {
                accountNumber = account.AccountNumber,
                clientFullName = fullName,
                balance = account.Balance,
                type = account.Type,
                status = account.Status,
                transactions = new
                {
                    page = request.Page,
                    pageSize = pageSize,
                    totalRecords = totalRecords,
                    totalPages = totalPages,
                    data = mappedTransactions
                }
            };

            return response;
        }
    }
}