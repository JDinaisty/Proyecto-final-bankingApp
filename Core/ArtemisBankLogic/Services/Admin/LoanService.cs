using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.LoanVM;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;

namespace ArtemisBankLogic.Services.Admin
{
    public class LoanService : ILoanService
    {
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericReadRepository<CreditCard> _creditCardReadRepo;
        private readonly IGenericReadRepository<AmortizationQuota> _quotaReadRepo;  
        private readonly IGenericWriteRepository<AmortizationQuota> _quotaWriteRepo; 
        private readonly IUserQueriesService _userQueriesService;
        private readonly IEmailService _emailService;
        private readonly ITransactionProcessingService _transactionProcessor;

        public LoanService(
            IGenericReadRepository<Loan> loanReadRepo,
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericReadRepository<CreditCard> creditCardReadRepo,
            IGenericReadRepository<AmortizationQuota> quotaReadRepo,   
            IGenericWriteRepository<AmortizationQuota> quotaWriteRepo,
            IUserQueriesService userQueriesService,
            IEmailService emailService,
            ITransactionProcessingService transactionProcessor)
        {
            _loanReadRepo = loanReadRepo;
            _savingsReadRepo = savingsReadRepo;
            _creditCardReadRepo = creditCardReadRepo;
            _quotaReadRepo = quotaReadRepo;     
            _quotaWriteRepo = quotaWriteRepo;   
            _userQueriesService = userQueriesService;
            _emailService = emailService;
            _transactionProcessor = transactionProcessor;
        }

        public async Task<ResponseDto> AssignLoanAsync(LoanSaveViewModel vm, string adminUserName)
        {
            var response = new ResponseDto { HasError = false };

            var clientR = await _userQueriesService.GetByIdAsync(vm.ClientId);
            var client = clientR.Data;
            if (client == null || !client.IsActive)
            {
                response.HasError = true;
                response.Error = "El cliente seleccionado no existe o no se encuentra activo.";
                return response;
            }

            var allClientLoans = await _loanReadRepo.GetAllAsync();
            if (allClientLoans.Any(l => l.ClientId == vm.ClientId && l.Status == "Activo"))
            {
                response.HasError = true;
                response.Error = "Este cliente ya tiene un préstamo activo asignado.";
                return response;
            }

            var allSavings = await _savingsReadRepo.GetAllAsync();
            var mainAccount = allSavings.FirstOrDefault(s => s.ClientId == vm.ClientId && s.Type == "Principal" && s.Status == "Activa");

            if (mainAccount == null)
            {
                response.HasError = true;
                response.Error = "El cliente no tiene una cuenta de ahorro principal activa para recibir el desembolso del préstamo.";
                return response;
            }

            double P = (double)vm.CapitalAmount;
            double r = (double)(vm.AnnualInterestRate / 100m) / 12.0;
            int n = vm.TermInMonths;

            double C = r == 0 ? P / n : P * (r * Math.Pow(1 + r, n)) / (Math.Pow(1 + r, n) - 1);
            decimal monthlyInstallment = Math.Round((decimal)C, 2);
            decimal totalToPay = monthlyInstallment * n;

            if (!vm.ConfirmHighRisk)
            {
                decimal averageSystemDebt = await CalculateAverageSystemDebtAsync();

                var clientLoans = allClientLoans.Where(l => l.ClientId == vm.ClientId && l.Status == "Activo").ToList();
                var allCards = await _creditCardReadRepo.GetAllAsync();
                var clientCards = allCards.Where(c => c.ClientId == vm.ClientId && c.Status == "Activa").ToList();

                decimal currentClientDebt = clientLoans.Sum(l => l.PendingAmount) + clientCards.Sum(c => c.CurrentDebt);
                decimal projectedDebt = currentClientDebt + totalToPay;

                if (currentClientDebt > averageSystemDebt)
                {
                    response.HasError = true;
                    response.Error = "Este cliente se considera de alto riesgo, ya que su deuda actual supera el promedio del sistema.";
                    return response;
                }
                else if (projectedDebt > averageSystemDebt)
                {
                    response.HasError = true;
                    response.Error = "Asignar este préstamo convertirá al cliente en un cliente de alto riesgo, ya que su deuda superará el umbral promedio del sistema.";
                    return response;
                }
            }

            var newLoan = new Loan
            {
                Id = Guid.NewGuid(),
                LoanNumber = GenerateUnique9DigitNumber(),
                CapitalAmount = vm.CapitalAmount,
                TermInMonths = vm.TermInMonths,
                AnnualInterestRate = vm.AnnualInterestRate,
                PendingAmount = totalToPay,
                Status = "Activo",
                ClientId = vm.ClientId,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            decimal pendingCapital = vm.CapitalAmount;
            DateTime nextDueDate = DateTime.UtcNow.Date.AddDays(1);

            for (int i = 1; i <= n; i++)
            {
                decimal interestForMonth = Math.Round(pendingCapital * (decimal)r, 2);
                decimal capitalForMonth = monthlyInstallment - interestForMonth;

                if (i == n)
                {
                    capitalForMonth = pendingCapital;
                    monthlyInstallment = capitalForMonth + interestForMonth;
                }

                newLoan.AmortizationQuotas.Add(new AmortizationQuota
                {
                    Id = Guid.NewGuid(),
                    InstallmentNumber = i,
                    DueDate = nextDueDate,
                    InstallmentAmount = monthlyInstallment,
                    InterestAmount = interestForMonth,
                    CapitalAmount = capitalForMonth,
                    PendingInstallmentAmount = monthlyInstallment,
                    PaymentStatus = "Pendiente",
                    IsLate = false,
                    LoanId = newLoan.Id,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                });

                pendingCapital -= capitalForMonth;
                nextDueDate = nextDueDate.AddMonths(1);
            }

            await _transactionProcessor.CreateLoanAsync(newLoan);
            await _transactionProcessor.UpdateSavingsAccountBalanceAsync(mainAccount.Id, vm.CapitalAmount, isCredit: true);

            var disbursementTx = new Transaction
            {
                Id = Guid.NewGuid(),
                TransactionDate = DateTime.UtcNow,
                Amount = vm.CapitalAmount,
                TransactionType = "CRÉDITO",
                Origin = newLoan.LoanNumber,
                Beneficiary = mainAccount.AccountNumber,
                Status = "APROBADA",
                SavingsAccountId = mainAccount.Id,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            await _transactionProcessor.CreateTransactionAsync(disbursementTx);

            try
            {
                var emailDto = new EmailRequestDto
                {
                    To = client.Email,
                    Subject = "Préstamo aprobado",
                    HtmlBody = $"Hola {client.FirstName},<br/>" +
                               $"Su préstamo ha sido aprobado correctamente.<br/>" +
                               $"Número de préstamo: {newLoan.LoanNumber}<br/>" +
                               $"Monto aprobado: RD${newLoan.CapitalAmount}<br/>" +
                               $"Plazo: {newLoan.TermInMonths} meses<br/>" +
                               $"Tasa de interés anual: {newLoan.AnnualInterestRate}%<br/>" +
                               $"Cuota mensual: RD${monthlyInstallment}<br/><br/>" +
                               $"El monto aprobado ha sido depositado en su cuenta de ahorro principal."
                };
                await _emailService.SendAsync(emailDto);
            }
            catch { }

            response.Error = "Préstamo asignado correctamente.";
            return response;
        }

        public async Task<ResponseDto> UpdateInterestRateAsync(Guid loanId, decimal newRate)
        {
            var response = new ResponseDto { HasError = false };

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

            if (newRate < 0)
            {
                response.HasError = true;
                response.Error = "La tasa de interés anual no puede ser negativa.";
                return response;
            }

            if (!loanQuotas.Any())
            {
                response.HasError = true;
                response.Error = "El préstamo no tiene cuotas de amortización registradas.";
                return response;
            }

            var futurePendingQuotas = loanQuotas
                .Where(q => q.PaymentStatus.Equals("Pendiente", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (!futurePendingQuotas.Any())
            {
                response.HasError = true;
                response.Error = "No existen cuotas pendientes para recalcular.";
                return response;
            }

            double r = (double)(newRate / 100m) / 12.0;
            decimal capitalToAmortize = futurePendingQuotas.Sum(q => q.CapitalAmount);
            int remainingMonths = futurePendingQuotas.Count;

            double P = (double)capitalToAmortize;
            double C = r == 0 ? P / remainingMonths : P * (r * Math.Pow(1 + r, remainingMonths)) / (Math.Pow(1 + r, remainingMonths) - 1);
            decimal newMonthlyInstallment = Math.Round((decimal)C, 2);

            decimal pendingCapital = capitalToAmortize;
            decimal newTotalPendingAmount = 0;

            foreach (var quota in futurePendingQuotas)
            {
                decimal interestForMonth = Math.Round(pendingCapital * (decimal)r, 2);
                decimal capitalForMonth = newMonthlyInstallment - interestForMonth;

                if (quota == futurePendingQuotas.Last())
                {
                    capitalForMonth = pendingCapital;
                    newMonthlyInstallment = capitalForMonth + interestForMonth;
                }

                await _transactionProcessor.UpdateAmortizationQuotaAsync(quota.Id, q =>
                {
                    q.InstallmentAmount = newMonthlyInstallment;
                    q.InterestAmount = interestForMonth;
                    q.CapitalAmount = capitalForMonth;
                    q.PendingInstallmentAmount = newMonthlyInstallment;
                });

                pendingCapital -= capitalForMonth;
                newTotalPendingAmount += newMonthlyInstallment;
            }

            var untouchedQuotas = loanQuotas.Except(futurePendingQuotas).ToList();
            decimal newPendingAmount = untouchedQuotas.Sum(q => q.PendingInstallmentAmount) + newTotalPendingAmount;

            await _transactionProcessor.UpdateLoanInterestRateAsync(loan.Id, newRate, newPendingAmount);

            try
            {
                var clientR = await _userQueriesService.GetByIdAsync(loan.ClientId);
                var client = clientR.Data;
                var nextQuota = futurePendingQuotas.First();

                var emailDto = new EmailRequestDto
                {
                    To = client.Email,
                    Subject = "Actualización de tasa de interés de préstamo",
                    HtmlBody = $"Hola {client.FirstName},<br/><br/>" +
                               $"La tasa de interés de su préstamo {loan.LoanNumber} ha sido actualizada.<br/>" +
                               $"Nueva tasa de interés anual: {newRate}%<br/>" +
                               $"Nuevo valor de la próxima cuota: RD${nextQuota.InstallmentAmount}<br/>" +
                               $"Fecha de vencimiento de la próxima cuota: {nextQuota.DueDate:dd/MM/yyyy}<br/><br/>" +
                               $"Esta modificación aplica únicamente a las cuotas futuras pendientes."
                };
                await _emailService.SendAsync(emailDto);
            }
            catch { }

            return response;
        }

        private async Task<decimal> CalculateAverageSystemDebtAsync()
        {
            var activeClientsR = await _userQueriesService.GetUsersByRoleAsync("Cliente", true);
            var activeClients = activeClientsR.Data;
            if (activeClients == null || !activeClients.Any()) return 0;

            var loans = await _loanReadRepo.GetAllAsync();
            var activeLoans = loans.Where(l => l.Status == "Activo").ToList();

            var cards = await _creditCardReadRepo.GetAllAsync();
            var activeCards = cards.Where(c => c.Status == "Activa").ToList();

            decimal totalDebt = activeLoans.Sum(l => l.PendingAmount) + activeCards.Sum(c => c.CurrentDebt);
            return totalDebt / activeClients.Count;
        }

        private string GenerateUnique9DigitNumber()
        {
            var random = new Random();
            return random.Next(100000000, 999999999).ToString();
        }
        public async Task ProcessOverdueLoansAsync()
        {
            // 1. Obtener todos los préstamos activos
            var allLoans = await _loanReadRepo.GetAllAsync();
            var activeLoans = allLoans.Where(l => l.Status == "Activo").ToList();

            // 2. Obtener todas las cuotas
            var allQuotas = await _quotaReadRepo.GetAllAsync();

            // 3. Evaluar cuotas por cada préstamo activo
            foreach (var loan in activeLoans)
            {
                var loanQuotas = allQuotas.Where(q => q.LoanId == loan.Id).ToList();

                foreach (var quota in loanQuotas)
                {
                    // Regla A: Marcar como atrasada si la fecha ya pasó y NO está pagada completamente
                    if (quota.PaymentStatus != "Pagada" && quota.DueDate.Date < DateTime.Today)
                    {
                        if (!quota.IsLate) // Solo actualizar si hay un cambio en el estado
                        {
                            await _quotaWriteRepo.UpdateAsync(quota.Id, q => q.IsLate = true);
                        }
                    }
                    // Regla B: Si una cuota atrasada es pagada posteriormente, quitar el atraso
                    else if (quota.PaymentStatus == "Pagada" && quota.IsLate)
                    {
                        await _quotaWriteRepo.UpdateAsync(quota.Id, q => q.IsLate = false);
                    }
                }
            }
        }
    }
}