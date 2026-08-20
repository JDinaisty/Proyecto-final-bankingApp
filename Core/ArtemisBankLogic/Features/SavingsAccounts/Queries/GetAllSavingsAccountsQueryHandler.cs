using MediatR;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using ArtemisBankLogic.DTOs.General;
using Core.Application.DTOs.SavingsAccounts;
using Core.Application.Interfaces.Identity;
using AutoMapper;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace ArtemisBankLogic.Features.SavingsAccounts.Queries
{
    public class GetAllSavingsAccountsQueryHandler : IRequestHandler<GetAllSavingsAccountsQuery, ResponseDto<object>>
    {
        private readonly IGenericReadRepository<SavingsAccount> _accountReadRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IMapper _mapper;

        public GetAllSavingsAccountsQueryHandler(
            IGenericReadRepository<SavingsAccount> accountReadRepo,
            IUserQueriesService userQueriesService,
            IMapper mapper)
        {
            _accountReadRepo = accountReadRepo;
            _userQueriesService = userQueriesService;
            _mapper = mapper;
        }

        public async Task<ResponseDto<object>> Handle(GetAllSavingsAccountsQuery request, CancellationToken cancellationToken)
        {
            var response = new ResponseDto<object> { HasError = false };

            if (request.Page <= 0 || request.PageSize <= 0)
            {
                response.HasError = true;
                response.Error = "Los parámetros de paginación deben ser mayores que cero.";
                return response;
            }

            int pageSize = request.PageSize > 20 ? 20 : request.PageSize;

            var allAccounts = await _accountReadRepo.GetAllAsync();
            IEnumerable<SavingsAccount> query = allAccounts;

            // Obtener usuarios para cruzar la información
            var usersResponse = await _userQueriesService.GetAllAsync(null);
            var users = usersResponse.Data ?? new List<Core.Application.DTOs.User.UserReadDto>();

            // 1. Filtro por Identificación (Cédula)
            if (!string.IsNullOrEmpty(request.Identification))
            {
                var targetUsers = users.Where(u => u.Identification == request.Identification).Select(u => u.id).ToList();
                query = query.Where(a => targetUsers.Contains(a.ClientId));
            }

            // 2. Filtro por Estado
            bool hasStatusFilter = !string.IsNullOrEmpty(request.Status) && request.Status.ToLower() != "todas";
            if (hasStatusFilter)
            {
                string statusFilter = request.Status.ToLower() == "activa" ? "Activa" : "Cancelada";
                query = query.Where(a => a.Status == statusFilter);
            }

            // 3. Filtro por Tipo
            if (!string.IsNullOrEmpty(request.Type) && request.Type.ToLower() != "todas")
            {
                string typeFilter = request.Type.ToLower() == "principal" ? "Principal" : "Secundaria";
                query = query.Where(a => a.Type == typeFilter);
            }

            // 4. Ordenamiento estricto
            if (!string.IsNullOrEmpty(request.Identification) && !hasStatusFilter)
            {
                // Primero activas, luego canceladas, y dentro de cada grupo de más reciente a más antigua
                query = query.OrderBy(a => a.Status == "Activa" ? 0 : 1)
                             .ThenByDescending(a => a.Id);
            }
            else
            {
                // Orden por defecto
                query = query.OrderByDescending(a => a.Id);
            }

            // 5. Paginación
            int totalRecords = query.Count();
            int totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);
            var pagedAccounts = query.Skip((request.Page - 1) * pageSize).Take(pageSize).ToList();

            // 6. Mapeo y llenado de propiedades ignoradas
            var finalDataList = new List<SavingsAccountReadDto>();

            foreach (var account in pagedAccounts)
            {
                var mappedDto = _mapper.Map<SavingsAccountReadDto>(account);
                var user = users.FirstOrDefault(u => u.id == account.ClientId);

                var finalizedDto = mappedDto with
                {
                    ClientFullName = user != null ? $"{user.FirstName} {user.LastName}" : "Desconocido",
                    Identification = user != null ? user.Identification : "Desconocido"
                };

                finalDataList.Add(finalizedDto);
            }

            response.Data = new
            {
                page = request.Page,
                pageSize = pageSize,
                totalRecords = totalRecords,
                totalPages = totalPages,
                data = finalDataList
            };

            return response;
        }
    }
}