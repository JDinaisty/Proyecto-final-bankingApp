using MediatR;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.DTOs.Loan;
using Core.Application.Interfaces.Identity;
using AutoMapper;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Features.Loans.Queries
{
    public class GetLoanByIdQueryHandler : IRequestHandler<GetLoanByIdQuery, ResponseDto<LoanDetailsReadDto>>
    {
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IMapper _mapper;

        public GetLoanByIdQueryHandler(
            IGenericReadRepository<Loan> loanReadRepo,
            IUserQueriesService userQueriesService,
            IMapper mapper)
        {
            _loanReadRepo = loanReadRepo;
            _userQueriesService = userQueriesService;
            _mapper = mapper;
        }

        public async Task<ResponseDto<LoanDetailsReadDto>> Handle(GetLoanByIdQuery request, CancellationToken cancellationToken)
        {
            var response = new ResponseDto<LoanDetailsReadDto> { HasError = false };

            // Validar si el string que llega en la URL es un GUID válido
            if (!Guid.TryParse(request.Id, out Guid loanId))
            {
                response.HasError = true;
                response.Error = "NOT_FOUND";
                return response;
            }

            // Obtener el préstamo
            var allLoans = await _loanReadRepo.GetAllAsync();
            var loan = allLoans.FirstOrDefault(l => l.Id == loanId);

            if (loan == null)
            {
                response.HasError = true;
                response.Error = "NOT_FOUND";
                return response;
            }

            // Obtener datos del cliente usando el servicio
            var userResponse = await _userQueriesService.GetByIdAsync(loan.ClientId);
            var user = userResponse?.Data;

            // Mapeo inicial usando AutoMapper (Aquí se mapean las AmortizationQuotas automáticamente)
            var mappedDto = _mapper.Map<LoanDetailsReadDto>(loan);

            // Llenar campos ignorados en el AutoMapper usando 'with'
            var finalizedDto = mappedDto with
            {
                ClientFullName = user != null ? $"{user.FirstName} {user.LastName}" : "Desconocido",
                MonthlyInstallment = loan.AmortizationQuotas?.FirstOrDefault()?.InstallmentAmount ?? 0m,
                ClientPaymentStatus = (loan.AmortizationQuotas != null && loan.AmortizationQuotas.Any(q => q.IsLate)) ? "En mora" : "Al día"
            };

            response.Data = finalizedDto;
            return response;
        }
    }
}