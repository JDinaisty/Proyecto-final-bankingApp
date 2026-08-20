using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.LoanVM;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;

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
        private readonly ILogger<LoanService> _logger;

        public LoanService(
            IGenericReadRepository<Loan> loanReadRepo,
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericReadRepository<CreditCard> creditCardReadRepo,
            IGenericReadRepository<AmortizationQuota> quotaReadRepo,
            IGenericWriteRepository<AmortizationQuota> quotaWriteRepo,
            IUserQueriesService userQueriesService,
            IEmailService emailService,
            ITransactionProcessingService transactionProcessor,
            ILogger<LoanService> logger)
        {
            _loanReadRepo = loanReadRepo;
            _savingsReadRepo = savingsReadRepo;
            _creditCardReadRepo = creditCardReadRepo;
            _quotaReadRepo = quotaReadRepo;
            _quotaWriteRepo = quotaWriteRepo;
            _userQueriesService = userQueriesService;
            _emailService = emailService;
            _transactionProcessor = transactionProcessor;
            _logger = logger;
        }

        public async Task<ResponseDto> AssignLoanAsync(LoanSaveViewModel vm, string adminUserName)
        {
            try
            {
                var response = new ResponseDto { HasError = false };

                var clientR = await _userQueriesService.GetByIdAsync(vm.ClientId);
                var client = clientR.Data;
                if (client == null || !client.IsActive)
                {
                    return new ResponseDto { HasError = true, Error = "El cliente seleccionado no existe o no se encuentra activo." };
                }

                var allClientLoans = await _loanReadRepo.GetAllAsync();
                if (allClientLoans.Any(l => l.ClientId == vm.ClientId && l.Status == "Activo"))
                {
                    return new ResponseDto { HasError = true, Error = "Este cliente ya tiene un préstamo activo asignado." };
                }

                var allSavings = await _savingsReadRepo.GetAllAsync();
                var mainAccount = allSavings.FirstOrDefault(s => s.ClientId == vm.ClientId && s.Type == "Principal" && s.Status == "Activa");

                if (mainAccount == null)
                {
                    return new ResponseDto { HasError = true, Error = "El cliente no tiene una cuenta de ahorro principal activa para recibir el desembolso del préstamo." };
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
                        return new ResponseDto { HasError = true, Error = "Este cliente se considera de alto riesgo, ya que su deuda actual supera el promedio del sistema." };
                    }
                    else if (projectedDebt > averageSystemDebt)
                    {
                        return new ResponseDto { HasError = true, Error = "Asignar este préstamo convertirá al cliente en un cliente de alto riesgo, ya que su deuda superará el umbral promedio del sistema." };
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

                // Regla: Creación de préstamos[cite: 35]
                _logger.LogInformation("Creación de préstamo exitosa. Préstamo {LoanNumber} asignado al cliente {ClientId} por un monto de {Amount}. Admin: {AdminUser}",
                    newLoan.LoanNumber, vm.ClientId, vm.CapitalAmount, adminUserName);

                try
                {
                    var emailDto = new EmailRequestDto
                    {
                        To = client.Email,
                        Subject = "Préstamo aprobado",
                        HtmlBody = $"Hola {client.FirstName},<br/>Su préstamo ha sido aprobado correctamente..."
                    };
                    await _emailService.SendAsync(emailDto);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "El préstamo {LoanNumber} fue creado correctamente, pero no fue posible enviar el correo al cliente.", newLoan.LoanNumber);
                }

                response.Error = "Préstamo asignado correctamente.";
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error interno al intentar asignar el préstamo al cliente {ClientId}.", vm.ClientId);
                return new ResponseDto { HasError = true, Error = "Error interno al procesar el préstamo." };
            }
        }

        public async Task<ResponseDto> UpdateInterestRateAsync(Guid loanId, decimal newRate)
        {
            try
            {
                var response = new ResponseDto { HasError = false };

                var loansWithQuotas = await _loanReadRepo.GetAllAsync(l => l.Id == loanId, "AmortizationQuotas");
                var loan = loansWithQuotas.FirstOrDefault();

                if (loan == null) return new ResponseDto { HasError = true, Error = "NOT_FOUND" };
                if (loan.Status != "Activo") return new ResponseDto { HasError = true, Error = "Solo se puede modificar la tasa de interés de préstamos activos." };
                if (newRate < 0) return new ResponseDto { HasError = true, Error = "La tasa de interés anual no puede ser negativa." };

                var loanQuotas = loan.AmortizationQuotas.OrderBy(q => q.InstallmentNumber).ToList();
                if (!loanQuotas.Any()) return new ResponseDto { HasError = true, Error = "El préstamo no tiene cuotas de amortización registradas." };

                var futurePendingQuotas = loanQuotas.Where(q => q.PaymentStatus.Equals("Pendiente", StringComparison.OrdinalIgnoreCase)).ToList();
                if (!futurePendingQuotas.Any()) return new ResponseDto { HasError = true, Error = "No existen cuotas pendientes para recalcular." };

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

                _logger.LogInformation("Tasa de interés del préstamo {LoanNumber} actualizada a {NewRate}%. Nuevo saldo pendiente proyectado: {PendingAmount}.",
                    loan.LoanNumber, newRate, newPendingAmount);

                try
                {
                    var clientR = await _userQueriesService.GetByIdAsync(loan.ClientId);
                    var emailDto = new EmailRequestDto { To = clientR.Data.Email, Subject = "Actualización de tasa de interés", HtmlBody = "..." };
                    await _emailService.SendAsync(emailDto);
                }
                catch { }

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar la tasa de interés del préstamo {LoanId}.", loanId);
                return new ResponseDto { HasError = true, Error = "Error interno al procesar la actualización." };
            }
        }

        private async Task<decimal> CalculateAverageSystemDebtAsync()
        {
            // (Código de cálculo sin cambios para ahorrar espacio visual, su funcionamiento es correcto)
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
            try
            {
                var allLoans = await _loanReadRepo.GetAllAsync();
                var activeLoans = allLoans.Where(l => l.Status == "Activo").ToList();
                var allQuotas = await _quotaReadRepo.GetAllAsync();

                foreach (var loan in activeLoans)
                {
                    var loanQuotas = allQuotas.Where(q => q.LoanId == loan.Id).ToList();
                    foreach (var quota in loanQuotas)
                    {
                        if (quota.PaymentStatus != "Pagada" && quota.DueDate.Date < DateTime.Today)
                        {
                            if (!quota.IsLate)
                            {
                                await _quotaWriteRepo.UpdateAsync(quota.Id, q => q.IsLate = true);
                                _logger.LogInformation("Cuota de amortización {QuotaId} del préstamo {LoanId} marcada como Atrasada.", quota.Id, loan.Id);
                            }
                        }
                        else if (quota.PaymentStatus == "Pagada" && quota.IsLate)
                        {
                            await _quotaWriteRepo.UpdateAsync(quota.Id, q => q.IsLate = false);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en el proceso automático de cuotas atrasadas de préstamos.");
                throw;
            }
        }
    }
}