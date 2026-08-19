using MediatR;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using ArtemisBankLogic.DTOs.General;
using Core.Application.DTOs.Loans;
using Core.Application.Interfaces.Identity;
using AutoMapper;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace ArtemisBankLogic.Features.Loans.Queries
{
    public class GetAllLoansQueryHandler : IRequestHandler<GetAllLoansQuery, ResponseDto<object>>
    {
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IMapper _mapper;

        public GetAllLoansQueryHandler(
            IGenericReadRepository<Loan> loanReadRepo,
            IUserQueriesService userQueriesService,
            IMapper mapper)
        {
            _loanReadRepo = loanReadRepo;
            _userQueriesService = userQueriesService;
            _mapper = mapper;
        }

        public async Task<ResponseDto<object>> Handle(GetAllLoansQuery request, CancellationToken cancellationToken)
        {
            var response = new ResponseDto<object> { HasError = false };

            // Reglas de paginación
            if (request.Page <= 0 || request.PageSize <= 0)
            {
                response.HasError = true;
                response.Error = "Parámetros inválidos";
                return response;
            }

            int pageSize = request.PageSize > 20 ? 20 : request.PageSize;

            // 1. Obtener todos los préstamos (Asegúrate de que el Generic Repo incluya AmortizationQuotas)
            var allLoans = await _loanReadRepo.GetAllAsync();
            IEnumerable<Loan> query = allLoans;

            // 2. Obtener usuarios usando tu servicio
            var usersResponse = await _userQueriesService.GetAllAsync(null);
            var users = usersResponse.Data ?? new List<Core.Application.DTOs.User.UserReadDto>();

            // 3. Filtro por Identificación (Cédula)
            if (!string.IsNullOrEmpty(request.Identification))
            {
                // Busca los usuarios que coincidan con la cédula y filtra los préstamos
                var targetUsers = users.Where(u => u.Identification == request.Identification).Select(u => u.Id).ToList();
                query = query.Where(l => targetUsers.Contains(l.ClientId));
            }

            // 4. Filtro por Estado
            bool hasStatusFilter = !string.IsNullOrEmpty(request.Status) && request.Status.ToLower() != "todos";
            if (hasStatusFilter)
            {
                string statusFilter = request.Status.ToLower() == "activos" ? "Activo" : "Completado";
                query = query.Where(l => l.Status == statusFilter);
            }

            // 5. Ordenamiento estricto
            if (!string.IsNullOrEmpty(request.Identification) && !hasStatusFilter)
            {
                // Si busca por cédula sin estado: primero activos, luego completados, y del más reciente al más antiguo
                query = query.OrderBy(l => l.Status == "Activo" ? 0 : 1)
                             .ThenByDescending(l => l.Id);
            }
            else
            {
                // Por defecto: del más reciente al más antiguo
                query = query.OrderByDescending(l => l.Id);
            }

            // 6. Paginación
            int totalRecords = query.Count();
            int totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);
            var pagedLoans = query.Skip((request.Page - 1) * pageSize).Take(pageSize).ToList();

            // 7. Mapeo con AutoMapper y asignación a tu record
            var finalDataList = new List<LoanReadDto>();

            foreach (var originalLoan in pagedLoans)
            {
                // Mapeo inicial (los campos ignorados quedan por defecto)
                var mappedDto = _mapper.Map<LoanReadDto>(originalLoan);
                var user = users.FirstOrDefault(u => u.Id == originalLoan.ClientId);

                // Llenamos las propiedades ignoradas usando 'with' ya que LoanReadDto es un record
                var finalizedDto = mappedDto with
                {
                    ClientFullName = user != null ? $"{user.FirstName} {user.LastName}" : "Desconocido",
                    MonthlyInstallment = originalLoan.AmortizationQuotas?.FirstOrDefault()?.InstallmentAmount ?? 0m,
                    ClientPaymentStatus = (originalLoan.AmortizationQuotas != null && originalLoan.AmortizationQuotas.Any(q => q.IsLate)) ? "En mora" : "Al día"
                };

                finalDataList.Add(finalizedDto);
            }

            // 8. Armar JSON final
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