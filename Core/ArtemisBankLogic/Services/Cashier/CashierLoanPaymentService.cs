using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using ArtemisBankLogic.ViewModels.LoanVM;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Services
{
    public class CashierLoanPaymentService : ICashierLoanPaymentService
    {
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericWriteRepository<SavingsAccount> _savingsWriteRepo;
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly IGenericWriteRepository<Loan> _loanWriteRepo;
        private readonly IGenericWriteRepository<Transaction> _transactionWriteRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IEmailService _emailService;

        public CashierLoanPaymentService(
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericWriteRepository<SavingsAccount> savingsWriteRepo,
            IGenericReadRepository<Loan> loanReadRepo,
            IGenericWriteRepository<Loan> loanWriteRepo,
            IGenericWriteRepository<Transaction> transactionWriteRepo,
            IUserQueriesService userQueriesService,
            IEmailService emailService)
        {
            _savingsReadRepo = savingsReadRepo;
            _savingsWriteRepo = savingsWriteRepo;
            _loanReadRepo = loanReadRepo;
            _loanWriteRepo = loanWriteRepo;
            _transactionWriteRepo = transactionWriteRepo;
            _userQueriesService = userQueriesService;
            _emailService = emailService;
        }

        public async Task<(bool HasError, string ErrorMessage, CashierLoanPaymentConfirmViewModel? Data)> ValidateLoanPaymentAsync(CashierLoanPaymentViewModel vm)
        {
            if (vm.Amount <= 0)
                return (true, "El monto a pagar debe ser mayor que cero.", null);

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var account = allAccounts.FirstOrDefault(a => a.AccountNumber == vm.SourceAccountNumber && a.Status == "Activa");

            if (account == null)
                return (true, "El número de cuenta ingresado no corresponde a una cuenta válida o activa.", null);

            var allLoans = await _loanReadRepo.GetAllAsync();
            var loan = allLoans.FirstOrDefault(l => l.LoanNumber == vm.LoanNumber && l.Status == "Activo");

            if (loan == null)
                return (true, "El número de préstamo ingresado no corresponde a un préstamo válido o activo.", null);

            if (loan.PendingAmount <= 0)
                return (true, "El préstamo seleccionado no tiene deuda pendiente.", null);

            // REGLA: Calcular el monto efectivo para evitar pagar de más
            decimal effectiveAmount = Math.Min(vm.Amount, loan.PendingAmount);

            if (account.Balance < effectiveAmount)
                return (true, "El monto ingresado excede el saldo disponible de la cuenta origen.", null);

            var sourceClientResponse = await _userQueriesService.GetByIdAsync(account.ClientId);
            var loanClientResponse = await _userQueriesService.GetByIdAsync(loan.ClientId);

            var sourceClient = sourceClientResponse.Data;
            var loanClient = loanClientResponse.Data;

            var data = new CashierLoanPaymentConfirmViewModel
            {
                SourceAccountId = account.Id,
                LoanId = loan.Id,
                SourceOwnerName = $"{sourceClient?.FirstName} {sourceClient?.LastName}",
                SourceAccountNumber = account.AccountNumber,
                LoanOwnerName = $"{loanClient?.FirstName} {loanClient?.LastName}",
                LoanNumber = loan.LoanNumber,
                EnteredAmount = vm.Amount,
                EffectiveAmount = effectiveAmount,
                SourceOwnerEmail = sourceClient?.Email ?? string.Empty,
                LoanOwnerEmail = loanClient?.Email ?? string.Empty
            };

            return (false, string.Empty, data);
        }

        public async Task<ResponseDto> ProcessLoanPaymentAsync(CashierLoanPaymentConfirmViewModel vm, string cashierId)
        {
            var response = new ResponseDto { HasError = false };

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var account = allAccounts.FirstOrDefault(a => a.Id == vm.SourceAccountId);

            var allLoans = await _loanReadRepo.GetAllAsync();
            var loan = allLoans.FirstOrDefault(l => l.Id == vm.LoanId);

            if (account != null && loan != null)
            {
                // 1. Debitar de la cuenta de ahorro
                await _savingsWriteRepo.UpdateAsync(account.Id, a => { a.Balance -= vm.EffectiveAmount; });

                // 2. Reducir deuda del préstamo (y saldar si llega a 0)
                await _loanWriteRepo.UpdateAsync(loan.Id, l =>
                {
                    l.PendingAmount -= vm.EffectiveAmount;
                    if (l.PendingAmount <= 0)
                    {
                        l.Status = "Saldado";
                    }
                });

                // 3. Registrar transacción DÉBITO
                Guid.TryParse(cashierId, out Guid cashierGuid);
                var transaction = new Transaction
                {
                    Id = Guid.NewGuid(),
                    TransactionDate = DateTime.UtcNow,
                    Amount = vm.EffectiveAmount,
                    TransactionType = "DÉBITO",
                    Origin = vm.SourceAccountNumber,
                    Beneficiary = vm.LoanNumber, // El préstamo es el beneficiario de este débito
                    Status = "APROBADA",
                    CashierId = cashierGuid,
                    SavingsAccountId = account.Id,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };
                await _transactionWriteRepo.CreateAsync(transaction);
            }

            // 4. Enviar correos
            try
            {
                string last4Account = vm.SourceAccountNumber.Substring(Math.Max(0, vm.SourceAccountNumber.Length - 4));
                string last4Loan = vm.LoanNumber.Substring(Math.Max(0, vm.LoanNumber.Length - 4));
                string subject = $"Pago realizado a préstamo {last4Loan}";

                string bodyTemplate = $@"
                    <h3>Pago realizado a préstamo {last4Loan}</h3>
                    <p>Hola <strong>{{0}}</strong>,</p>
                    <p>Se ha procesado un pago para el préstamo terminado en <strong>{last4Loan}</strong>.</p>
                    <p><strong>Monto pagado:</strong> RD${vm.EffectiveAmount:N2}</p>
                    <p><strong>Cuenta origen terminada en:</strong> {last4Account}</p>
                    <p><strong>Fecha y hora:</strong> {DateTime.Now:dd/MM/yyyy hh:mm:ss tt}</p>
                    <p><i>Si usted no reconoce esta operación, comuníquese con la entidad bancaria.</i></p>";

                // Correo al dueño del préstamo
                await _emailService.SendAsync(new EmailRequestDto
                {
                    To = vm.LoanOwnerEmail,
                    Subject = subject,
                    HtmlBody = string.Format(bodyTemplate, vm.LoanOwnerName)
                });

                // Si el dueño de la cuenta es diferente, también se le envía un correo
                if (vm.LoanOwnerEmail != vm.SourceOwnerEmail)
                {
                    await _emailService.SendAsync(new EmailRequestDto
                    {
                        To = vm.SourceOwnerEmail,
                        Subject = subject,
                        HtmlBody = string.Format(bodyTemplate, vm.SourceOwnerName)
                    });
                }

                response.Error = "Pago de préstamo procesado exitosamente.";
            }
            catch
            {
                response.Error = "El pago fue realizado correctamente, pero no fue posible enviar el correo de notificación.";
            }

            return response;
        }
    }
}