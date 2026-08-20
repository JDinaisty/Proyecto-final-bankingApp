using MediatR;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.DTOs.Loan;
using Core.Application.Interfaces.Identity;
using AutoMapper;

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

            if (!Guid.TryParse(request.Id, out Guid loanId))
            {
                response.HasError = true;
                response.Error = "NOT_FOUND";
                return response;
            }

            // AQUÍ ESTÁ EL SECRETO: Pasamos "AmortizationQuotas" como parámetro de inclusión
            var loans = await _loanReadRepo.GetAllAsync(l => l.Id == loanId, "AmortizationQuotas");
            var loan = loans.FirstOrDefault();

            if (loan == null)
            {
                response.HasError = true;
                response.Error = "NOT_FOUND";
                return response;
            }

            var userResponse = await _userQueriesService.GetByIdAsync(loan.ClientId);
            var user = userResponse?.Data;

            // AutoMapper mapeará automáticamente la propiedad 'Amortization' gracias a que el Repo ya trajo las cuotas
            var mappedDto = _mapper.Map<LoanDetailsReadDto>(loan);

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