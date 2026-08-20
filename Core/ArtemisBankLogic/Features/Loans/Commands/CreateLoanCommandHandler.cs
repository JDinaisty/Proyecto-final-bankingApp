using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using Application.DTOs;
using ArtemisBankLogic.DTOs.General;
using AutoMapper.Internal;
using Core.Domain.Entities;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Core.Application.Interfaces.Identity;

namespace ArtemisBankLogic.Features.Loans.Commands
{
    public class CreateLoanCommandHandler : IRequestHandler<CreateLoanCommand, CreateLoanResponse>
    {
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly IGenericWriteRepository<Loan> _loanWriteRepo;
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericWriteRepository<SavingsAccount> _savingsWriteRepo;
        private readonly IGenericReadRepository<CreditCard> _creditCardReadRepo;
        private readonly IGenericWriteRepository<Transaction> _transactionWriteRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IEmailService _emailService;

        public CreateLoanCommandHandler(
            IGenericReadRepository<Loan> loanReadRepo,
            IGenericWriteRepository<Loan> loanWriteRepo,
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericWriteRepository<SavingsAccount> savingsWriteRepo,
            IGenericReadRepository<CreditCard> creditCardReadRepo,
            IGenericWriteRepository<Transaction> transactionWriteRepo,
            IEmailService emailService,
            IUserQueriesService userQueriesService)
        {
            _loanReadRepo = loanReadRepo;
            _loanWriteRepo = loanWriteRepo;
            _savingsReadRepo = savingsReadRepo;
            _savingsWriteRepo = savingsWriteRepo;
            _creditCardReadRepo = creditCardReadRepo;
            _transactionWriteRepo = transactionWriteRepo;
            _emailService = emailService;
            _userQueriesService = userQueriesService;
        }

        public async Task<CreateLoanResponse> Handle(CreateLoanCommand request, CancellationToken cancellationToken)
        {
            // 1. Validaciones iniciales
            var validTerms = new List<int> { 6, 12, 18, 24, 30, 36, 42, 48, 54, 60 };
            if (!validTerms.Contains(request.TermInMonths))
            {
                return new CreateLoanResponse { HasError = true, Error = "El plazo seleccionado no es válido." };
            }

            var allLoans = await _loanReadRepo.GetAllAsync();
            if (allLoans.Any(l => l.ClientId == request.ClientId && l.Status == "Activo"))
            {
                return new CreateLoanResponse { HasError = true, Error = "Este cliente ya tiene un préstamo activo asignado." };
            }

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var mainAccount = allAccounts.FirstOrDefault(a => a.ClientId == request.ClientId && a.Type == "Principal" && a.Status == "Activa");

            if (mainAccount == null)
            {
                return new CreateLoanResponse { HasError = true, Error = "El cliente no tiene una cuenta de ahorro principal activa para recibir el desembolso." };
            }

            // 2. Cálculo de la Cuota Mensual (Sistema Francés)
            decimal monthlyInterestRate = (request.AnnualInterestRate / 100m) / 12m;
            decimal monthlyQuota = 0m;

            if (request.AnnualInterestRate == 0)
            {
                monthlyQuota = request.CapitalAmount / request.TermInMonths;
            }
            else
            {
                double r = (double)monthlyInterestRate;
                double n = request.TermInMonths;
                double p = (double)request.CapitalAmount;
                double quota = p * (r * Math.Pow(1 + r, n)) / (Math.Pow(1 + r, n) - 1);
                monthlyQuota = (decimal)quota;
            }

            monthlyQuota = Math.Round(monthlyQuota, 2);
            decimal totalToPay = monthlyQuota * request.TermInMonths;

            // 3. Evaluación de Alto Riesgo
            var activeClientIds = allAccounts.Where(a => a.Status == "Activa" && a.Type == "Principal").Select(a => a.ClientId).Distinct().ToList();
            int totalActiveClients = activeClientIds.Count;

            var allCards = await _creditCardReadRepo.GetAllAsync();

            decimal totalSystemDebt = allLoans.Where(l => l.Status == "Activo").Sum(l => l.PendingAmount) +
                                      allCards.Where(c => c.Status == "Activa").Sum(c => c.CurrentDebt);

            decimal averageSystemDebt = totalActiveClients > 0 ? totalSystemDebt / totalActiveClients : 0m;

            decimal clientCurrentDebt = allLoans.Where(l => l.ClientId == request.ClientId && l.Status == "Activo").Sum(l => l.PendingAmount) +
                                        allCards.Where(c => c.ClientId == request.ClientId && c.Status == "Activa").Sum(c => c.CurrentDebt);

            decimal clientProjectedDebt = clientCurrentDebt + totalToPay;

            if ((clientCurrentDebt > averageSystemDebt || clientProjectedDebt > averageSystemDebt) && !request.ConfirmHighRisk)
            {
                return new CreateLoanResponse
                {
                    HasError = true,
                    IsHighRiskConflict = true,
                    RiskData = new
                    {
                        message = "Asignar este préstamo convertirá al cliente en un cliente de alto riesgo, ya que su deuda superará el umbral promedio del sistema.",
                        riskType = "ProjectedHighRisk",
                        currentDebt = Math.Round(clientCurrentDebt, 2),
                        projectedDebt = Math.Round(clientProjectedDebt, 2),
                        averageDebt = Math.Round(averageSystemDebt, 2)
                    }
                };
            }

            // 4. Registro del Préstamo y Generación de Tabla de Amortización
            string newLoanNumber = GenerateUniqueLoanNumber(allLoans.Select(l => l.LoanNumber), allAccounts.Select(a => a.AccountNumber));

            var loan = new Loan
            {
                LoanNumber = newLoanNumber,
                CapitalAmount = request.CapitalAmount,
                TermInMonths = request.TermInMonths,
                AnnualInterestRate = request.AnnualInterestRate,
                PendingAmount = totalToPay,
                Status = "Activo",
                ClientId = request.ClientId,
                AdminUserId = request.AdminUserId,
                AmortizationQuotas = new List<AmortizationQuota>()
            };

            decimal remainingCapital = request.CapitalAmount;
            DateTime currentDueDate = DateTime.UtcNow.AddMonths(1);

            for (int i = 1; i <= request.TermInMonths; i++)
            {
                decimal interestPortion = Math.Round(remainingCapital * monthlyInterestRate, 2);
                decimal capitalPortion = Math.Round(monthlyQuota - interestPortion, 2);

                // Ajuste exacto en la última cuota para evitar descuadres por redondeo
                if (i == request.TermInMonths)
                {
                    capitalPortion = remainingCapital;
                    monthlyQuota = capitalPortion + interestPortion;
                }

                loan.AmortizationQuotas.Add(new AmortizationQuota
                {
                    InstallmentNumber = i,
                    DueDate = currentDueDate,
                    InstallmentAmount = monthlyQuota,
                    InterestAmount = interestPortion,
                    CapitalAmount = capitalPortion,
                    PendingInstallmentAmount = monthlyQuota,
                    PaymentStatus = "Pendiente",
                    IsLate = false
                });

                remainingCapital -= capitalPortion;
                currentDueDate = currentDueDate.AddMonths(1);
            }

            await _loanWriteRepo.CreateAsync(loan);

            // 5. Desembolso a la cuenta principal
            await _savingsWriteRepo.UpdateAsync(mainAccount.Id, a => { a.Balance += request.CapitalAmount; });

            // 6. Registro de Transacción
            var trans = new Transaction
            {
                TransactionDate = DateTime.UtcNow,
                Amount = request.CapitalAmount,
                TransactionType = "CRÉDITO",
                Origin = loan.LoanNumber,
                Beneficiary = mainAccount.AccountNumber,
                Status = "APROBADA",
                SavingsAccountId = mainAccount.Id
            };
            await _transactionWriteRepo.CreateAsync(trans);

            // 7. Envío de Correo Electrónico al cliente
            try
            {
                string emailBody = $@"
                    Hola,<br><br>
                    Su préstamo ha sido aprobado correctamente.<br><br>
                    <b>Número de préstamo:</b> {loan.LoanNumber}<br>
                    <b>Monto aprobado:</b> RD${request.CapitalAmount}<br>
                    <b>Plazo:</b> {request.TermInMonths} meses<br>
                    <b>Tasa de interés anual:</b> {request.AnnualInterestRate}%<br>
                    <b>Cuota mensual:</b> RD${monthlyQuota}<br><br>
                    El monto aprobado ha sido depositado en su cuenta de ahorro principal.
                ";

                await _emailService.SendAsync(new EmailRequestDto
                {
                    To = "cliente@artemis.com",
                    Subject = "Préstamo aprobado",
                    HtmlBody = emailBody
                });
            }
            catch (Exception)
            {
            }

            var user = await _userQueriesService.GetByIdAsync(request.ClientId);

            // 8. Preparar respuesta exitosa (201 Created)
            return new CreateLoanResponse
            {
                HasError = false,
                LoanData = new
                {
                    id = loan.Id,
                    loanNumber = loan.LoanNumber,
                    clientId = request.ClientId,
                    clientFullName = $"{user.Data.FirstName} {user.Data.LastName}",
                    capitalAmount = request.CapitalAmount,
                    termInMonths = request.TermInMonths,
                    annualInterestRate = request.AnnualInterestRate,
                    monthlyInstallment = monthlyQuota,
                    totalAmountToPay = totalToPay,
                    status = loan.Status,
                    createdAt = DateTime.UtcNow
                }
            };
        }

        private string GenerateUniqueLoanNumber(IEnumerable<string> existingLoans, IEnumerable<string> existingAccounts)
        {
            var random = new Random();
            string number;
            do
            {
                number = random.Next(100000000, 999999999).ToString();
            } while (existingLoans.Contains(number) || existingAccounts.Contains(number));
            return number;
        }
    }
}