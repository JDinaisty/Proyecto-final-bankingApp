using MediatR;
using ArtemisBankLogic.DTOs.General;
using System;

namespace ArtemisBankLogic.Features.HermesPay.Queries
{
    public class GetCommerceTransactionsQuery : IRequest<ResponseDto<object>>
    {
        // Datos de la URL
        public Guid UrlCommerceId { get; set; }

        // Datos del Token JWT
        public string UserRole { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;

        // Paginación
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}