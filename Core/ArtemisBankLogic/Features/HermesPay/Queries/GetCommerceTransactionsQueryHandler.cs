using MediatR;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using ArtemisBankLogic.DTOs.General;
using Core.Application.DTOs.HermesPay;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Features.HermesPay.Queries
{
    public class GetCommerceTransactionsQueryHandler : IRequestHandler<GetCommerceTransactionsQuery, ResponseDto<object>>
    {
        private readonly IGenericReadRepository<Commerce> _commerceReadRepo;
        private readonly IGenericReadRepository<Transaction> _transactionReadRepo;
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;

        public GetCommerceTransactionsQueryHandler(
            IGenericReadRepository<Commerce> commerceReadRepo,
            IGenericReadRepository<Transaction> transactionReadRepo,
            IGenericReadRepository<SavingsAccount> savingsReadRepo)
        {
            _commerceReadRepo = commerceReadRepo;
            _transactionReadRepo = transactionReadRepo;
            _savingsReadRepo = savingsReadRepo;
        }

        public async Task<ResponseDto<object>> Handle(GetCommerceTransactionsQuery request, CancellationToken cancellationToken)
        {
            var response = new ResponseDto<object> { HasError = false };

            if (request.Page <= 0 || request.PageSize <= 0)
            {
                response.HasError = true;
                response.Error = "Parámetros inválidos";
                return response;
            }

            int pageSize = request.PageSize > 20 ? 20 : request.PageSize;
            var allCommerces = await _commerceReadRepo.GetAllAsync();

            Guid targetCommerceId = request.UrlCommerceId;

            // Regla de Comportamiento: Si es Comercio, se sobreescribe el ID enviado en la URL
            if (request.UserRole == "Comercio")
            {
                var userCommerce = allCommerces.FirstOrDefault(c => c.ApplicationUserId.ToString() == request.UserId);

                if (userCommerce == null)
                {
                    response.HasError = true;
                    response.Error = "FORBIDDEN";
                    return response;
                }

                targetCommerceId = userCommerce.Id;
            }

            var commerce = allCommerces.FirstOrDefault(c => c.Id == targetCommerceId);

            if (commerce == null)
            {
                response.HasError = true;
                response.Error = "NOT_FOUND";
                return response;
            }

            // Validar que el comercio tiene un usuario válido para buscar su cuenta
            if (string.IsNullOrEmpty(commerce.ApplicationUserId.ToString()) || !Guid.TryParse(commerce.ApplicationUserId.ToString(), out Guid commerceUserId))
            {
                response.HasError = true;
                response.Error = "El comercio no tiene un usuario válido asociado.";
                return response;
            }

            // Buscar la cuenta principal DEL COMERCIO
            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var mainAccount = allAccounts.FirstOrDefault(a => a.ClientId == commerceUserId && a.Type == "Principal");

            if (mainAccount == null)
            {
                response.HasError = true;
                response.Error = "El usuario de comercio no tiene una cuenta de ahorro principal activa.";
                return response;
            }

            // Buscar transacciones dirigidas específicamente a esta cuenta
            var allTransactions = await _transactionReadRepo.GetAllAsync();

            var commerceTransactions = allTransactions
                .Where(t => t.SavingsAccountId == mainAccount.Id && t.TransactionType == "CRÉDITO")
                .OrderByDescending(t => t.TransactionDate)
                .ToList();

            // Paginación
            int totalRecords = commerceTransactions.Count;
            int totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);
            var pagedTransactions = commerceTransactions.Skip((request.Page - 1) * pageSize).Take(pageSize).ToList();

            // Mapeo al DTO
            var dataList = pagedTransactions.Select(t => new CommerceTransactionReadDto
            {
                Id = t.Id.ToString(),
                TransactionDate = t.TransactionDate.ToString("yyyy-MM-ddTHH:mm:ss"),
                Amount = t.Amount,
                CardLastFourDigits = t.Origin, // El origen guarda los últimos 4 dígitos
                Status = t.Status
            }).ToList();

            response.Data = new
            {
                page = request.Page,
                pageSize = pageSize,
                totalRecords = totalRecords,
                totalPages = totalPages,
                commerceId = commerce.Id,
                commerceName = commerce.Name,
                data = dataList
            };

            return response;
        }
    }
}