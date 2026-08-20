using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.Interfaces.Services.Client;
using ArtemisBankLogic.ViewModels.ClientTransactionVM;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Services.Client
{
    public class ClientTransactionService : IClientTransactionService
    {
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericReadRepository<CreditCard> _cardReadRepo;
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly IGenericReadRepository<AmortizationQuota> _quotaReadRepo;
        private readonly IGenericReadRepository<Beneficiary> _beneficiaryReadRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IEmailService _emailService;
        private readonly ITransactionProcessingService _transactionProcessor;
        private readonly ILogger<ClientTransactionService> _logger;

        public ClientTransactionService(
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericReadRepository<CreditCard> cardReadRepo,
            IGenericReadRepository<Loan> loanReadRepo,
            IGenericReadRepository<AmortizationQuota> quotaReadRepo,
            IGenericReadRepository<Beneficiary> beneficiaryReadRepo,
            IUserQueriesService userQueriesService,
            IEmailService emailService,
            ITransactionProcessingService transactionProcessor,
            ILogger<ClientTransactionService> logger)
        {
            _savingsReadRepo = savingsReadRepo;
            _cardReadRepo = cardReadRepo;
            _loanReadRepo = loanReadRepo;
            _quotaReadRepo = quotaReadRepo;
            _beneficiaryReadRepo = beneficiaryReadRepo;
            _userQueriesService = userQueriesService;
            _emailService = emailService;
            _transactionProcessor = transactionProcessor;
            _logger = logger;
        }

        public async Task<ResponseDto> ValidateExpressTransferAsync(TransactionExpressViewModel vm, Guid clientId)
        {
            var response = new ResponseDto { HasError = false };

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var sourceAccount = allAccounts.FirstOrDefault(a => a.Id == vm.SourceAccountId && a.ClientId == clientId && a.Status == "Activa");
            var destAccount = allAccounts.FirstOrDefault(a => a.AccountNumber == vm.DestinationAccountNumber && a.Status == "Activa");

            if (sourceAccount == null) return Error("La cuenta de origen seleccionada no es válida o no está activa.");
            if (destAccount == null) return Error("El número de cuenta ingresado no corresponde a una cuenta válida.");
            if (sourceAccount.Id == destAccount.Id) return Error("La cuenta destino no puede ser la misma cuenta de origen.");
            if (sourceAccount.Balance < vm.Amount) return Error("El monto ingresado excede el saldo disponible de la cuenta seleccionada.");

            var destUserResponse = await _userQueriesService.GetByIdAsync(destAccount.ClientId);
            var destUser = destUserResponse.Data;
            response.Error = $"{destUser.FirstName} {destUser.LastName}";
            return response;
        }

        public async Task<ResponseDto> ExpressTransferAsync(TransactionExpressViewModel vm, Guid clientId)
        {
            try
            {
                var validation = await ValidateExpressTransferAsync(vm, clientId);
                if (validation.HasError) return validation;

                var allAccounts = await _savingsReadRepo.GetAllAsync();
                var sourceAccount = allAccounts.First(a => a.Id == vm.SourceAccountId);
                var destAccount = allAccounts.First(a => a.AccountNumber == vm.DestinationAccountNumber);

                await _transactionProcessor.UpdateSavingsAccountBalanceAsync(sourceAccount.Id, vm.Amount, isCredit: false);
                await _transactionProcessor.UpdateSavingsAccountBalanceAsync(destAccount.Id, vm.Amount, isCredit: true);

                var debitTx = new Transaction { Id = Guid.NewGuid(), TransactionDate = DateTime.UtcNow, Amount = vm.Amount, TransactionType = "DÉBITO", Origin = sourceAccount.AccountNumber, Beneficiary = destAccount.AccountNumber, Status = "APROBADA", SavingsAccountId = sourceAccount.Id, CreatedAt = DateTime.UtcNow, IsActive = true };
                var creditTx = new Transaction { Id = Guid.NewGuid(), TransactionDate = DateTime.UtcNow, Amount = vm.Amount, TransactionType = "CRÉDITO", Origin = sourceAccount.AccountNumber, Beneficiary = destAccount.AccountNumber, Status = "APROBADA", SavingsAccountId = destAccount.Id, CreatedAt = DateTime.UtcNow, IsActive = true };

                await _transactionProcessor.CreateTransactionAsync(debitTx);
                await _transactionProcessor.CreateTransactionAsync(creditTx);

                _logger.LogInformation("Transferencia Express (o a Beneficiario) APROBADA. Origen: {SourceAcc}. Destino: {DestAcc}. Monto: {Amount}. Cliente: {ClientId}.",
                    sourceAccount.AccountNumber, destAccount.AccountNumber, vm.Amount, clientId);

                await SendTransferEmailsAsync(sourceAccount, destAccount, vm.Amount);

                return new ResponseDto { HasError = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al procesar transferencia Express para el cliente {ClientId}.", clientId);
                return Error("Ocurrió un error inesperado al procesar la transferencia.");
            }
        }

        public async Task<ResponseDto> PayCreditCardAsync(CreditCardPaymentViewModel vm, Guid clientId)
        {
            try
            {
                var allAccounts = await _savingsReadRepo.GetAllAsync();
                var sourceAccount = allAccounts.FirstOrDefault(a => a.Id == vm.SourceAccountId && a.ClientId == clientId && a.Status == "Activa");
                if (sourceAccount == null) return Error("La cuenta de origen no es válida.");
                if (sourceAccount.Balance < vm.Amount) return Error("No dispone del monto requerido en la cuenta seleccionada.");

                var allCards = await _cardReadRepo.GetAllAsync();
                var destCard = allCards.FirstOrDefault(c => c.Id == vm.DestinationCreditCardId && c.ClientId == clientId && c.Status == "Activa");
                if (destCard == null) return Error("La tarjeta seleccionada no es válida.");
                if (destCard.CurrentDebt <= 0) return Error("La tarjeta seleccionada no tiene deuda pendiente.");

                decimal effectiveAmount = Math.Min(vm.Amount, destCard.CurrentDebt);

                if (sourceAccount.Balance < effectiveAmount) return Error("No dispone de fondos suficientes.");

                await _transactionProcessor.UpdateSavingsAccountBalanceAsync(sourceAccount.Id, effectiveAmount, isCredit: false);
                await _transactionProcessor.UpdateCreditCardDebtAsync(destCard.Id, effectiveAmount, isPayment: true);

                string cardLastFour = destCard.CardNumber.Substring(Math.Max(0, destCard.CardNumber.Length - 4));

                var debitTx = new Transaction { Id = Guid.NewGuid(), TransactionDate = DateTime.UtcNow, Amount = effectiveAmount, TransactionType = "DÉBITO", Origin = sourceAccount.AccountNumber, Beneficiary = cardLastFour, Status = "APROBADA", SavingsAccountId = sourceAccount.Id, CreatedAt = DateTime.UtcNow, IsActive = true };
                await _transactionProcessor.CreateTransactionAsync(debitTx);

                _logger.LogInformation("Pago a Tarjeta de Crédito APROBADO. Cuenta Origen: {SourceAcc}. Tarjeta Destino: {CardEnd}. Monto Efectivo: {Amount}. Cliente: {ClientId}.",
                    sourceAccount.AccountNumber, cardLastFour, effectiveAmount, clientId);

                var userResponse = await _userQueriesService.GetByIdAsync(clientId);
                try
                {
                    var email = new EmailRequestDto { To = userResponse.Data.Email, Subject = $"Pago realizado a la tarjeta {cardLastFour}", HtmlBody = $"Monto pagado: RD${effectiveAmount}<br/>Cuenta de origen terminada en: {sourceAccount.AccountNumber.Substring(Math.Max(0, sourceAccount.AccountNumber.Length - 4))}<br/>Fecha: {DateTime.Now:dd/MM/yyyy HH:mm:ss}" };
                    await _emailService.SendAsync(email);
                }
                catch (Exception emailEx) { _logger.LogWarning(emailEx, "Fallo al enviar el correo de pago de tarjeta para el cliente {ClientId}.", clientId); }

                return new ResponseDto { HasError = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al procesar pago de tarjeta de crédito para el cliente {ClientId}.", clientId);
                return Error("Ocurrió un error inesperado al procesar el pago.");
            }
        }

        public async Task<ResponseDto> PayLoanAsync(LoanPaymentViewModel vm, Guid clientId)
        {
            try
            {
                var allAccounts = await _savingsReadRepo.GetAllAsync();
                var sourceAccount = allAccounts.FirstOrDefault(a => a.Id == vm.SourceAccountId && a.ClientId == clientId && a.Status == "Activa");
                if (sourceAccount == null) return Error("La cuenta de origen no es válida.");
                if (sourceAccount.Balance < vm.Amount) return Error("No dispone del monto requerido en la cuenta seleccionada.");

                var allLoans = await _loanReadRepo.GetAllAsync();
                var destLoan = allLoans.FirstOrDefault(l => l.Id == vm.DestinationLoanId && l.ClientId == clientId && l.Status == "Activo");
                if (destLoan == null) return Error("El préstamo seleccionado no es válido.");

                var allQuotas = await _quotaReadRepo.GetAllAsync();
                var pendingQuotas = allQuotas.Where(q => q.LoanId == destLoan.Id && q.PaymentStatus != "Pagada")
                                             .OrderBy(q => q.InstallmentNumber).ToList();

                if (!pendingQuotas.Any()) return Error("El préstamo seleccionado no tiene cuotas pendientes de pago.");

                decimal effectiveAmount = Math.Min(vm.Amount, destLoan.PendingAmount);

                if (sourceAccount.Balance < effectiveAmount) return Error("No dispone de fondos suficientes.");

                await _transactionProcessor.UpdateSavingsAccountBalanceAsync(sourceAccount.Id, effectiveAmount, isCredit: false);

                decimal remainingPayment = effectiveAmount;

                foreach (var quota in pendingQuotas)
                {
                    if (remainingPayment <= 0) break;

                    if (remainingPayment >= quota.PendingInstallmentAmount)
                    {
                        remainingPayment -= quota.PendingInstallmentAmount;
                        await _transactionProcessor.UpdateAmortizationQuotaAsync(quota.Id, q => { q.PendingInstallmentAmount = 0; q.PaymentStatus = "Pagada"; q.IsLate = false; });
                    }
                    else
                    {
                        await _transactionProcessor.UpdateAmortizationQuotaAsync(quota.Id, q => { q.PendingInstallmentAmount -= remainingPayment; q.PaymentStatus = "Parcial"; });
                        remainingPayment = 0;
                    }
                }

                await _transactionProcessor.UpdateLoanPendingAmountAsync(destLoan.Id, effectiveAmount, isPayment: true);

                var debitTx = new Transaction { Id = Guid.NewGuid(), TransactionDate = DateTime.UtcNow, Amount = effectiveAmount, TransactionType = "DÉBITO", Origin = sourceAccount.AccountNumber, Beneficiary = destLoan.LoanNumber, Status = "APROBADA", SavingsAccountId = sourceAccount.Id, CreatedAt = DateTime.UtcNow, IsActive = true };
                await _transactionProcessor.CreateTransactionAsync(debitTx);

                _logger.LogInformation("Pago de Préstamo APROBADO. Cuenta Origen: {SourceAcc}. Préstamo: {LoanNum}. Monto Efectivo: {Amount}. Cliente: {ClientId}.",
                    sourceAccount.AccountNumber, destLoan.LoanNumber, effectiveAmount, clientId);

                var userR = await _userQueriesService.GetByIdAsync(clientId);
                try
                {
                    var email = new EmailRequestDto { To = userR.Data.Email, Subject = $"Pago realizado al préstamo {destLoan.LoanNumber}", HtmlBody = $"Monto pagado: RD${effectiveAmount}<br/>Préstamo: {destLoan.LoanNumber}<br/>Cuenta origen: {sourceAccount.AccountNumber.Substring(Math.Max(0, sourceAccount.AccountNumber.Length - 4))}<br/>Fecha: {DateTime.Now:dd/MM/yyyy HH:mm:ss}" };
                    await _emailService.SendAsync(email);
                }
                catch (Exception emailEx) { _logger.LogWarning(emailEx, "Fallo al enviar el correo de pago de préstamo para el cliente {ClientId}.", clientId); }

                return new ResponseDto { HasError = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al procesar pago de préstamo para el cliente {ClientId}.", clientId);
                return Error("Ocurrió un error inesperado al procesar el pago del préstamo.");
            }
        }

        public async Task<ResponseDto> ValidateBeneficiaryTransferAsync(BeneficiaryTransactionViewModel vm, Guid clientId)
        {
            var response = new ResponseDto { HasError = false };

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var sourceAccount = allAccounts.FirstOrDefault(a => a.Id == vm.SourceAccountId && a.ClientId == clientId && a.Status == "Activa");
            if (sourceAccount == null) return Error("La cuenta de origen no es válida.");
            if (sourceAccount.Balance < vm.Amount) return Error("No dispone de fondos suficientes para realizar esta transacción.");

            var allBeneficiaries = await _beneficiaryReadRepo.GetAllAsync();
            var beneficiary = allBeneficiaries.FirstOrDefault(b => b.Id == vm.BeneficiaryId && b.ClientId == clientId);
            if (beneficiary == null) return Error("El beneficiario seleccionado no es válido.");

            var destAccount = allAccounts.FirstOrDefault(a => a.AccountNumber == beneficiary.AccountNumber && a.Status == "Activa");
            if (destAccount == null) return Error("La cuenta del beneficiario no se encuentra disponible.");

            response.Error = $"{beneficiary.FirstName} {beneficiary.LastName}|{destAccount.AccountNumber}";
            return response;
        }

        public async Task<ResponseDto> BeneficiaryTransferAsync(BeneficiaryTransactionViewModel vm, Guid clientId)
        {
            var validation = await ValidateBeneficiaryTransferAsync(vm, clientId);
            if (validation.HasError) return validation;

            var allBeneficiaries = await _beneficiaryReadRepo.GetAllAsync();
            var beneficiary = allBeneficiaries.First(b => b.Id == vm.BeneficiaryId);

            var expressVm = new TransactionExpressViewModel
            {
                SourceAccountId = vm.SourceAccountId,
                DestinationAccountNumber = beneficiary.AccountNumber,
                Amount = vm.Amount
            };

            return await ExpressTransferAsync(expressVm, clientId); // ExpressTransfer ya tiene el Logger implementado
        }

        public async Task<ResponseDto> ValidateOwnTransferAsync(TransferViewModel vm, Guid clientId)
        {
            var response = new ResponseDto { HasError = false };

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var myAccounts = allAccounts.Where(a => a.ClientId == clientId && a.Status == "Activa").ToList();

            if (myAccounts.Count < 2) return Error("Debe tener al menos dos cuentas de ahorro activas para realizar una transferencia entre cuentas.");
            if (vm.SourceAccountId == vm.DestinationAccountId) return Error("La cuenta de origen y la cuenta de destino no pueden ser la misma.");

            var sourceAccount = myAccounts.FirstOrDefault(a => a.Id == vm.SourceAccountId);
            var destAccount = myAccounts.FirstOrDefault(a => a.Id == vm.DestinationAccountId);

            if (sourceAccount == null || destAccount == null) return Error("Una de las cuentas seleccionadas no es válida.");
            if (sourceAccount.Balance < vm.Amount) return Error("No dispone del monto requerido en la cuenta seleccionada.");

            response.Error = $"{sourceAccount.AccountNumber}|{destAccount.AccountNumber}";
            return response;
        }

        public async Task<ResponseDto> OwnTransferAsync(TransferViewModel vm, Guid clientId)
        {
            try
            {
                var validation = await ValidateOwnTransferAsync(vm, clientId);
                if (validation.HasError) return validation;

                var allAccounts = await _savingsReadRepo.GetAllAsync();
                var sourceAccount = allAccounts.First(a => a.Id == vm.SourceAccountId);
                var destAccount = allAccounts.First(a => a.Id == vm.DestinationAccountId);

                await _transactionProcessor.UpdateSavingsAccountBalanceAsync(sourceAccount.Id, vm.Amount, isCredit: false);
                await _transactionProcessor.UpdateSavingsAccountBalanceAsync(destAccount.Id, vm.Amount, isCredit: true);

                var debitTx = new Transaction { Id = Guid.NewGuid(), TransactionDate = DateTime.UtcNow, Amount = vm.Amount, TransactionType = "DÉBITO", Origin = sourceAccount.AccountNumber, Beneficiary = destAccount.AccountNumber, Status = "APROBADA", SavingsAccountId = sourceAccount.Id, CreatedAt = DateTime.UtcNow, IsActive = true };
                var creditTx = new Transaction { Id = Guid.NewGuid(), TransactionDate = DateTime.UtcNow, Amount = vm.Amount, TransactionType = "CRÉDITO", Origin = sourceAccount.AccountNumber, Beneficiary = destAccount.AccountNumber, Status = "APROBADA", SavingsAccountId = destAccount.Id, CreatedAt = DateTime.UtcNow, IsActive = true };

                await _transactionProcessor.CreateTransactionAsync(debitTx);
                await _transactionProcessor.CreateTransactionAsync(creditTx);

                _logger.LogInformation("Transferencia Entre Cuentas Propias APROBADA. Origen: {SourceAcc}. Destino: {DestAcc}. Monto: {Amount}. Cliente: {ClientId}.",
                    sourceAccount.AccountNumber, destAccount.AccountNumber, vm.Amount, clientId);

                var userR = await _userQueriesService.GetByIdAsync(clientId);
                try
                {
                    string sourceLast4 = sourceAccount.AccountNumber.Substring(Math.Max(0, sourceAccount.AccountNumber.Length - 4));
                    string destLast4 = destAccount.AccountNumber.Substring(Math.Max(0, destAccount.AccountNumber.Length - 4));

                    var email = new EmailRequestDto { To = userR.Data.Email, Subject = "Transferencia entre cuentas realizada", HtmlBody = $"Hola {userR.Data.FirstName},<br/><br/>Se ha realizado una transferencia entre sus cuentas de ahorro.<br/><br/>Cuenta origen terminada en: {sourceLast4}<br/>Cuenta destino terminada en: {destLast4}<br/>Monto transferido: RD${vm.Amount}<br/>Fecha y hora: {DateTime.Now:dd/MM/yyyy HH:mm:ss}<br/><br/>Si usted no reconoce esta operación, comuníquese con la entidad bancaria." };
                    await _emailService.SendAsync(email);
                }
                catch (Exception emailEx) { _logger.LogWarning(emailEx, "Fallo al enviar el correo de transferencia propia para el cliente {ClientId}.", clientId); }

                return new ResponseDto { HasError = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al procesar transferencia entre cuentas propias para el cliente {ClientId}.", clientId);
                return Error("Ocurrió un error inesperado al procesar la transferencia.");
            }
        }

        private ResponseDto Error(string message) => new ResponseDto { HasError = true, Error = message };

        private async Task SendTransferEmailsAsync(SavingsAccount sourceAccount, SavingsAccount destAccount, decimal amount)
        {
            try
            {
                var sourceUserR = await _userQueriesService.GetByIdAsync(sourceAccount.ClientId);
                var destUserR = await _userQueriesService.GetByIdAsync(destAccount.ClientId);

                var emailToSender = new EmailRequestDto { To = sourceUserR.Data.Email, Subject = $"Transacción realizada a la cuenta {destAccount.AccountNumber.Substring(Math.Max(0, destAccount.AccountNumber.Length - 4))}", HtmlBody = $"Monto: RD${amount}<br/>Fecha: {DateTime.Now:dd/MM/yyyy HH:mm:ss}<br/>Cuenta Destino: {destAccount.AccountNumber.Substring(Math.Max(0, destAccount.AccountNumber.Length - 4))}" };
                var emailToReceiver = new EmailRequestDto { To = destUserR.Data.Email, Subject = $"Transacción enviada desde la cuenta {sourceAccount.AccountNumber.Substring(Math.Max(0, sourceAccount.AccountNumber.Length - 4))}", HtmlBody = $"Monto recibido: RD${amount}<br/>Fecha: {DateTime.Now:dd/MM/yyyy HH:mm:ss}<br/>Cuenta Origen: {sourceAccount.AccountNumber.Substring(Math.Max(0, sourceAccount.AccountNumber.Length - 4))}" };

                await _emailService.SendAsync(emailToSender);
                await _emailService.SendAsync(emailToReceiver);
            }
            catch (Exception ex) { _logger.LogWarning(ex, "Fallo al enviar correos de notificación de transferencia entre cuentas."); }
        }
    }
}