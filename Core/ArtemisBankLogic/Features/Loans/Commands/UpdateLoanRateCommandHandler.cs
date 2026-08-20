using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using Application.DTOs;
using ArtemisBankLogic.DTOs.General;
using AutoMapper.Internal;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Features.Loans.Commands
{
    public class UpdateLoanRateCommandHandler : IRequestHandler<UpdateLoanRateCommand, ResponseDto>
    {
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly IGenericWriteRepository<Loan> _loanWriteRepo;
        private readonly IGenericWriteRepository<AmortizationQuota> _quotaWriteRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IEmailService _emailService;

        public UpdateLoanRateCommandHandler(
            IGenericReadRepository<Loan> loanReadRepo,
            IGenericWriteRepository<Loan> loanWriteRepo,
            IGenericWriteRepository<AmortizationQuota> quotaWriteRepo,
            IUserQueriesService userQueriesService,
            IEmailService emailService)
        {
            _loanReadRepo = loanReadRepo;
            _loanWriteRepo = loanWriteRepo;
            _quotaWriteRepo = quotaWriteRepo;
            _userQueriesService = userQueriesService;
            _emailService = emailService;
        }

        public async Task<ResponseDto> Handle(UpdateLoanRateCommand request, CancellationToken cancellationToken)
        {
            var response = new ResponseDto { HasError = false };

            if (!Guid.TryParse(request.Id, out Guid loanId))
            {
                response.HasError = true;
                response.Error = "NOT_FOUND"; // Etiqueta para el controlador
                return response;
            }

            if (request.AnnualInterestRate < 0)
            {
                response.HasError = true;
                response.Error = "La tasa de interés anual no puede ser negativa.";
                return response;
            }

            var loansWithQuotas = await _loanReadRepo.GetAllAsync(l => l.Id == loanId, "AmortizationQuotas");
            var loan = loansWithQuotas.FirstOrDefault();

            if (loan == null)
            {
                response.HasError = true;
                response.Error = "NOT_FOUND";
                return response;
            }

            var loanQuotas = loan.AmortizationQuotas.OrderBy(q => q.InstallmentNumber).ToList();

            if (loan == null)
            {
                response.HasError = true;
                response.Error = "NOT_FOUND";
                return response;
            }

            if (loan.Status != "Activo")
            {
                response.HasError = true;
                response.Error = "Solo se puede modificar la tasa de interés de préstamos activos.";
                return response;
            }

            // 1. Filtrar las cuotas futuras que aplican para el recálculo
            var futureQuotas = loan.AmortizationQuotas
                .Where(q => q.PaymentStatus == "Pendiente"
                            && q.PendingInstallmentAmount == q.InstallmentAmount // No parcialmente pagada
                            && !q.IsLate // No vencida
                            && q.DueDate.Date > DateTime.UtcNow.Date) // Posterior a hoy
                .OrderBy(q => q.InstallmentNumber)
                .ToList();

            if (!futureQuotas.Any())
            {
                response.HasError = true;
                response.Error = "No existen cuotas futuras pendientes para recalcular.";
                return response;
            }

            // 2. Calcular el capital restante a refinanciar
            decimal remainingCapital = futureQuotas.Sum(q => q.CapitalAmount);
            int n = futureQuotas.Count;
            decimal monthlyInterestRate = (request.AnnualInterestRate / 100m) / 12m;
            decimal newMonthlyQuota = 0m;

            // 3. Aplicar Sistema Francés para la nueva cuota
            if (monthlyInterestRate == 0)
            {
                newMonthlyQuota = remainingCapital / n;
            }
            else
            {
                double r = (double)monthlyInterestRate;
                double p = (double)remainingCapital;
                double quota = p * (r * Math.Pow(1 + r, n)) / (Math.Pow(1 + r, n) - 1);
                newMonthlyQuota = (decimal)Math.Round(quota, 2);
            }

            // 4. Actualizar las cuotas futuras
            decimal currentCapital = remainingCapital;

            for (int i = 0; i < n; i++)
            {
                var quota = futureQuotas[i];
                decimal interest = Math.Round(currentCapital * monthlyInterestRate, 2);
                decimal capital = Math.Round(newMonthlyQuota - interest, 2);

                if (i == n - 1)
                {
                    capital = currentCapital;
                    newMonthlyQuota = capital + interest;
                }

                // Guardar cambios en la cuota
                await _quotaWriteRepo.UpdateAsync(quota.Id, q =>
                {
                    q.InstallmentAmount = newMonthlyQuota;
                    q.InterestAmount = interest;
                    q.CapitalAmount = capital;
                    q.PendingInstallmentAmount = newMonthlyQuota;
                });

                currentCapital -= capital;
            }

            // 5. Actualizar el préstamo
            decimal newTotalPendingAmount = loan.AmortizationQuotas
                .Where(q => q.PaymentStatus != "Pagada")
                .Sum(q => futureQuotas.Any(fq => fq.Id == q.Id) ? newMonthlyQuota : q.PendingInstallmentAmount);

            await _loanWriteRepo.UpdateAsync(loan.Id, l =>
            {
                l.AnnualInterestRate = request.AnnualInterestRate;
                l.PendingAmount = newTotalPendingAmount;
            });

            // 6. Enviar correo al cliente
            try
            {
                var userResponse = await _userQueriesService.GetByIdAsync(loan.ClientId);
                var clientEmail = userResponse?.Data?.Email ?? "cliente@artemis.com";
                var nextQuota = futureQuotas.First();

                string emailBody = $@"
                    Hola,<br><br>
                    La tasa de interés de su préstamo {loan.LoanNumber} ha sido actualizada.<br><br>
                    <b>Nueva tasa de interés anual:</b> {request.AnnualInterestRate}%<br>
                    <b>Nuevo valor de la próxima cuota:</b> RD${nextQuota.InstallmentAmount}<br>
                    <b>Fecha de vencimiento de la próxima cuota:</b> {nextQuota.DueDate.ToString("dd/MM/yyyy")}<br><br>
                    Esta modificación aplica únicamente a las cuotas futuras pendientes.
                ";

                await _emailService.SendAsync(new EmailRequestDto
                {
                    To = clientEmail,
                    Subject = "Actualización de tasa de interés de préstamo",
                    HtmlBody = emailBody
                });
            }
            catch (Exception)
            {
                // Manejo de error silencioso según documento
            }

            return response;
        }
    }
}