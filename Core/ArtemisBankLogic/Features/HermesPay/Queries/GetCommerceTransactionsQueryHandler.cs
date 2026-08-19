using MediatR;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using ArtemisBankLogic.DTOs.General;
using Core.Application.DTOs.HermesPay;
using Core.Application.Interfaces.Identity;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace ArtemisBankLogic.Features.HermesPay.Queries
{
    public class GetCommerceTransactionsQueryHandler : IRequestHandler<GetCommerceTransactionsQuery, ResponseDto<object>>
    {
        private readonly IGenericReadRepository<Commerce> _commerceReadRepo;
        private readonly IGenericReadRepository<Transaction> _transactionReadRepo;
        private readonly IUserQueriesService _userQueriesService;

        public GetCommerceTransactionsQueryHandler(
            IGenericReadRepository<Commerce> commerceReadRepo,
            IGenericReadRepository<Transaction> transactionReadRepo,
            IUserQueriesService userQueriesService)
        {
            _commerceReadRepo = commerceReadRepo;
            _transactionReadRepo = transactionReadRepo;
            _userQueriesService = userQueriesService;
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

            // 1. Regla de Comportamiento según el Rol
            Guid targetCommerceId = request.UrlCommerceId;
            if (request.UserRole == "Comercio")
            {
                if (!request.TokenCommerceId.HasValue)
                {
                    response.HasError = true;
                    response.Error = "FORBIDDEN";
                    return response;
                }
                targetCommerceId = request.TokenCommerceId.Value;
            }

            // 2. Validar que el comercio exista
            var allCommerces = await _commerceReadRepo.GetAllAsync();
            var commerce = allCommerces.FirstOrDefault(c => c.Id == targetCommerceId);

            if (commerce == null)
            {
                response.HasError = true;
                response.Error = "NOT_FOUND";
                return response;
            }

            // 3. Buscar transacciones de los consumos aprobados hacia este comercio
            var allTransactions = await _transactionReadRepo.GetAllAsync();

            // Filtramos asumiendo que el Origin de un pago con tarjeta tiene 4 dígitos (los de la tarjeta)
            // y el TransactionType es CRÉDITO para el comercio.
            var commerceTransactions = allTransactions
                .Where(t => t.TransactionType == "CRÉDITO" && t.Origin.Length == 4)
                .OrderByDescending(t => t.TransactionDate)
                .ToList();

            // 4. Paginación
            int totalRecords = commerceTransactions.Count;
            int totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);
            var pagedTransactions = commerceTransactions.Skip((request.Page - 1) * pageSize).Take(pageSize).ToList();

            // 5. Mapeo manual al DTO de respuesta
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