using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.LoanVM;
using Core.Application.Interfaces.Identiti;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Services
{
    public class LoanService : ILoanService
    {
        private readonly IGenericWriteRepository<Loan> _loanWriteRepo;
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericWriteRepository<SavingsAccount> _savingsWriteRepo;
        private readonly IGenericWriteRepository<Transaction> _transactionWriteRepo;
        private readonly IGenericReadRepository<CreditCard> _creditCardReadRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IEmailService _emailService;

        public LoanService(
            IGenericWriteRepository<Loan> loanWriteRepo,
            IGenericReadRepository<Loan> loanReadRepo,
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericWriteRepository<SavingsAccount> savingsWriteRepo,
            IGenericWriteRepository<Transaction> transactionWriteRepo,
            IGenericReadRepository<CreditCard> creditCardReadRepo,
            IUserQueriesService userQueriesService,
            IEmailService emailService)
        {
            _loanWriteRepo = loanWriteRepo;
            _loanReadRepo = loanReadRepo;
            _savingsReadRepo = savingsReadRepo;
            _savingsWriteRepo = savingsWriteRepo;
            _transactionWriteRepo = transactionWriteRepo;
            _creditCardReadRepo = creditCardReadRepo;
            _userQueriesService = userQueriesService;
            _emailService = emailService;
        }

        public async Task<ResponseDto> AssignLoanAsync(LoanSaveViewModel vm, string adminUserName)
        {
            var response = new ResponseDto { HasError = false };

            // 1. Validar que el cliente exista y esté activo
            var client = await _userQueriesService.GetByIdAsync(vm.ClientId);
            if (client == null || !client.IsActive)
            {
                response.HasError = true;
                response.Error = "El cliente seleccionado no existe o no se encuentra activo.";
                return response;
            }

            // 2. Validar que no tenga un préstamo activo
            var allClientLoans = await _loanReadRepo.GetAllAsync();
            if (allClientLoans.Any(l => l.ClientId == vm.ClientId && l.Status == "Activo"))
            {
                response.HasError = true;
                response.Error = "Este cliente ya tiene un préstamo activo asignado.";
                return response;
            }

            // 3. Validar cuenta principal activa para el desembolso
            var allSavings = await _savingsReadRepo.GetAllAsync();
            var mainAccount = allSavings.FirstOrDefault(s => s.ClientId == vm.ClientId && s.Type == "Principal" && s.Status == "Activa");

            if (mainAccount == null)
            {
                response.HasError = true;
                response.Error = "El cliente no tiene una cuenta de ahorro principal activa para recibir el desembolso del préstamo.";
                return response;
            }

            // 4. Calcular Cuota Mensual y Total a Pagar
            double P = (double)vm.CapitalAmount;
            double r = (double)(vm.AnnualInterestRate / 100m) / 12.0;
            int n = vm.TermInMonths;

            double C = r == 0 ? P / n : P * (r * Math.Pow(1 + r, n)) / (Math.Pow(1 + r, n) - 1);
            decimal monthlyInstallment = Math.Round((decimal)C, 2);
            decimal totalToPay = monthlyInstallment * n;

            // 5. EVALUACION DE RIESGO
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

            // 6. Crear el Prestamo
            var newLoan = new Loan
            {
                LoanNumber = GenerateUnique9DigitNumber(),
                CapitalAmount = vm.CapitalAmount,
                TermInMonths = vm.TermInMonths,
                AnnualInterestRate = vm.AnnualInterestRate,
                PendingAmount = totalToPay,
                Status = "Activo",
                ClientId = vm.ClientId
            };

            // 7. Generar Tabla de Amortizacion
            decimal pendingCapital = vm.CapitalAmount;
            DateTime nextDueDate = DateTime.Today.AddMonths(1);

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
                    InstallmentNumber = i,
                    DueDate = nextDueDate,
                    InstallmentAmount = monthlyInstallment,
                    InterestAmount = interestForMonth,
                    CapitalAmount = capitalForMonth,
                    PendingInstallmentAmount = monthlyInstallment,
                    PaymentStatus = "Pendiente",
                    IsLate = false
                });

                pendingCapital -= capitalForMonth;
                nextDueDate = nextDueDate.AddMonths(1);
            }

            // 8. Desembolsar en Cuenta de Ahorro y Registrar Transacción
            var disbursementTx = new Transaction
            {
                TransactionDate = DateTime.UtcNow,
                Amount = vm.CapitalAmount,
                TransactionType = "CRÉDITO",
                Origin = newLoan.LoanNumber,
                Beneficiary = mainAccount.AccountNumber,
                Status = "APROBADA",
                SavingsAccountId = mainAccount.Id
            };

            await _loanWriteRepo.CreateAsync(newLoan);

            await _savingsWriteRepo.UpdateAsync(mainAccount.Id, account =>
            {
                account.Balance += vm.CapitalAmount;
            });

            await _transactionWriteRepo.CreateAsync(disbursementTx);

            // 9. Enviar Correo Electrónico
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
            catch
            {
                // El error de correo no revierte el préstamo según el documento
            }

            response.Error = "Préstamo asignado correctamente.";
            return response;
        }

        public async Task<ResponseDto> UpdateInterestRateAsync(Guid loanId, decimal newRate)
        {
            var response = new ResponseDto { HasError = false };

            var allLoans = await _loanReadRepo.GetAllAsync();
            var loan = allLoans.FirstOrDefault(l => l.Id == loanId);

            if (loan == null)
            {
                response.HasError = true;
                response.Error = "El préstamo seleccionado no existe.";
                return response;
            }

            if (loan.Status != "Activo")
            {
                response.HasError = true;
                response.Error = "Solo se puede modificar la tasa de interés de préstamos activos.";
                return response;
            }

            var futurePendingQuotas = loan.AmortizationQuotas
                .Where(q => q.PaymentStatus == "Pendiente" && q.DueDate > DateTime.Today)
                .OrderBy(q => q.InstallmentNumber)
                .ToList();

            if (!futurePendingQuotas.Any())
            {
                response.HasError = true;
                response.Error = "No existen cuotas futuras pendientes para recalcular.";
                return response;
            }

            // Logica de Recalculo de cuotas futuras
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

                quota.InstallmentAmount = newMonthlyInstallment;
                quota.InterestAmount = interestForMonth;
                quota.CapitalAmount = capitalForMonth;
                quota.PendingInstallmentAmount = newMonthlyInstallment;

                pendingCapital -= capitalForMonth;
                newTotalPendingAmount += newMonthlyInstallment;
            }

            var untouchedQuotas = loan.AmortizationQuotas.Except(futurePendingQuotas).ToList();
            decimal newPendingAmount = untouchedQuotas.Sum(q => q.PendingInstallmentAmount) + newTotalPendingAmount;

            await _loanWriteRepo.UpdateAsync(loan.Id, l =>
            {
                l.AnnualInterestRate = newRate;
                l.PendingAmount = newPendingAmount;
            });

            // Notificación por correo
            try
            {
                var client = await _userQueriesService.GetByIdAsync(loan.ClientId);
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

        // Métodos auxiliares
        private async Task<decimal> CalculateAverageSystemDebtAsync()
        {
            var activeClients = await _userQueriesService.GetUsersByRoleAsync("Cliente", true);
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
    }
}