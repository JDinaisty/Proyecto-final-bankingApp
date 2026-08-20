using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.LoanVM;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Services
{
    public class CashierLoanPaymentService : ICashierLoanPaymentService
    {
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IEmailService _emailService;
        private readonly ITransactionProcessingService _transactionProcessor;
        private readonly ILogger<CashierLoanPaymentService> _logger;

        public CashierLoanPaymentService(
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericReadRepository<Loan> loanReadRepo,
            IUserQueriesService userQueriesService,
            IEmailService emailService,
            ITransactionProcessingService transactionProcessor,
            ILogger<CashierLoanPaymentService> logger)
        {
            _savingsReadRepo = savingsReadRepo;
            _loanReadRepo = loanReadRepo;
            _userQueriesService = userQueriesService;
            _emailService = emailService;
            _transactionProcessor = transactionProcessor;
            _logger = logger;
        }

        public async Task<(bool HasError, string ErrorMessage, CashierLoanPaymentConfirmViewModel? Data)> ValidateLoanPaymentAsync(CashierLoanPaymentViewModel vm)
        {
            if (vm.Amount <= 0) return (true, "El monto a pagar debe ser mayor que cero.", null);

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var account = allAccounts.FirstOrDefault(a => a.AccountNumber == vm.SourceAccountNumber && a.Status == "Activa");
            if (account == null) return (true, "El número de cuenta ingresado no corresponde a una cuenta válida o activa.", null);

            var allLoans = await _loanReadRepo.GetAllAsync();
            var loan = allLoans.FirstOrDefault(l => l.LoanNumber == vm.LoanNumber && l.Status == "Activo");
            if (loan == null) return (true, "El número de préstamo ingresado no corresponde a un préstamo válido o activo.", null);

            if (loan.PendingAmount <= 0) return (true, "El préstamo seleccionado no tiene deuda pendiente.", null);

            decimal effectiveAmount = Math.Min(vm.Amount, loan.PendingAmount);

            if (account.Balance < effectiveAmount) return (true, "El monto ingresado excede el saldo disponible de la cuenta origen.", null);

            var sourceClientResponse = await _userQueriesService.GetByIdAsync(account.ClientId);
            var loanClientResponse = await _userQueriesService.GetByIdAsync(loan.ClientId);

            var data = new CashierLoanPaymentConfirmViewModel
            {
                SourceAccountId = account.Id,
                LoanId = loan.Id,
                SourceOwnerName = $"{sourceClientResponse.Data?.FirstName} {sourceClientResponse.Data?.LastName}",
                SourceAccountNumber = account.AccountNumber,
                LoanOwnerName = $"{loanClientResponse.Data?.FirstName} {loanClientResponse.Data?.LastName}",
                LoanNumber = loan.LoanNumber,
                EnteredAmount = vm.Amount,
                EffectiveAmount = effectiveAmount,
                SourceOwnerEmail = sourceClientResponse.Data?.Email ?? string.Empty,
                LoanOwnerEmail = loanClientResponse.Data?.Email ?? string.Empty
            };

            return (false, string.Empty, data);
        }

        public async Task<ResponseDto> ProcessLoanPaymentAsync(CashierLoanPaymentConfirmViewModel vm, string cashierId)
        {
            try
            {
                var response = new ResponseDto { HasError = false };
                var allAccounts = await _savingsReadRepo.GetAllAsync();
                var account = allAccounts.FirstOrDefault(a => a.Id == vm.SourceAccountId);

                var allLoans = await _loanReadRepo.GetAllAsync();
                var loan = allLoans.FirstOrDefault(l => l.Id == vm.LoanId);

                if (account != null && loan != null)
                {
                    await _transactionProcessor.UpdateSavingsAccountBalanceAsync(account.Id, vm.EffectiveAmount, isCredit: false);
                    await _transactionProcessor.UpdateLoanPendingAmountAsync(loan.Id, vm.EffectiveAmount, isPayment: true);

                    Guid.TryParse(cashierId, out Guid cashierGuid);
                    var transaction = new Transaction
                    {
                        Id = Guid.NewGuid(),
                        TransactionDate = DateTime.UtcNow,
                        Amount = vm.EffectiveAmount,
                        TransactionType = "DÉBITO",
                        Origin = vm.SourceAccountNumber,
                        Beneficiary = vm.LoanNumber,
                        Status = "APROBADA",
                        CashierId = cashierGuid,
                        SavingsAccountId = account.Id,
                        CreatedAt = DateTime.UtcNow,
                        IsActive = true
                    };
                    await _transactionProcessor.CreateTransactionAsync(transaction);

                    _logger.LogInformation("Pago a préstamo procesado exitosamente. Préstamo: {LoanNumber}. Monto Efectivo: {Amount}. Cajero: {CashierId}",
                        vm.LoanNumber, vm.EffectiveAmount, cashierId);
                }

                try
                {
                    string last4Account = vm.SourceAccountNumber.Substring(Math.Max(0, vm.SourceAccountNumber.Length - 4));
                    string last4Loan = vm.LoanNumber.Substring(Math.Max(0, vm.LoanNumber.Length - 4));
                    string subject = $"Pago realizado a préstamo {last4Loan}";
                    string bodyTemplate = $@"<h3>Pago realizado a préstamo {last4Loan}</h3><p>Hola <strong>{{0}}</strong>,</p><p>Se ha procesado un pago para el préstamo terminado en <strong>{last4Loan}</strong>.</p><p><strong>Monto pagado:</strong> RD${vm.EffectiveAmount:N2}</p><p><strong>Cuenta origen terminada en:</strong> {last4Account}</p><p><strong>Fecha y hora:</strong> {DateTime.Now:dd/MM/yyyy hh:mm:ss tt}</p>";

                    await _emailService.SendAsync(new EmailRequestDto { To = vm.LoanOwnerEmail, Subject = subject, HtmlBody = string.Format(bodyTemplate, vm.LoanOwnerName) });

                    if (vm.LoanOwnerEmail != vm.SourceOwnerEmail)
                    {
                        await _emailService.SendAsync(new EmailRequestDto { To = vm.SourceOwnerEmail, Subject = subject, HtmlBody = string.Format(bodyTemplate, vm.SourceOwnerName) });
                    }

                    response.Error = "Pago de préstamo procesado exitosamente.";
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "El pago al préstamo {LoanNumber} fue realizado, pero falló el envío de correos.", vm.LoanNumber);
                    response.Error = "El pago fue realizado correctamente, pero no fue posible enviar el correo de notificación.";
                }

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error crítico al procesar el pago al préstamo {LoanNumber} por el cajero {CashierId}.", vm.LoanNumber, cashierId);
                return new ResponseDto { HasError = true, Error = "Ocurrió un error inesperado al procesar el pago del préstamo." };
            }
        }
    }
}