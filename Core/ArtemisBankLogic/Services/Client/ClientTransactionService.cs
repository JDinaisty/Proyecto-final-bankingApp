using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.Interfaces.Services.Client;
using ArtemisBankLogic.ViewModels.ClientTransactionVM;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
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

        public ClientTransactionService(
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericReadRepository<CreditCard> cardReadRepo,
            IGenericReadRepository<Loan> loanReadRepo,
            IGenericReadRepository<AmortizationQuota> quotaReadRepo,
            IGenericReadRepository<Beneficiary> beneficiaryReadRepo,
            IUserQueriesService userQueriesService,
            IEmailService emailService,
            ITransactionProcessingService transactionProcessor)
        {
            _savingsReadRepo = savingsReadRepo;
            _cardReadRepo = cardReadRepo;
            _loanReadRepo = loanReadRepo;
            _quotaReadRepo = quotaReadRepo;
            _beneficiaryReadRepo = beneficiaryReadRepo;
            _userQueriesService = userQueriesService;
            _emailService = emailService;
            _transactionProcessor = transactionProcessor;
        }

        // --- TRANSACCIÓN EXPRESS ---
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
            var validation = await ValidateExpressTransferAsync(vm, clientId);
            if (validation.HasError) return validation;

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var sourceAccount = allAccounts.First(a => a.Id == vm.SourceAccountId);
            var destAccount = allAccounts.First(a => a.AccountNumber == vm.DestinationAccountNumber);

            // Uso de Transaction Processor
            await _transactionProcessor.UpdateSavingsAccountBalanceAsync(sourceAccount.Id, vm.Amount, isCredit: false);
            await _transactionProcessor.UpdateSavingsAccountBalanceAsync(destAccount.Id, vm.Amount, isCredit: true);

            var debitTx = new Transaction
            {
                Id = Guid.NewGuid(),
                TransactionDate = DateTime.UtcNow,
                Amount = vm.Amount,
                TransactionType = "DÉBITO",
                Origin = sourceAccount.AccountNumber,
                Beneficiary = destAccount.AccountNumber,
                Status = "APROBADA",
                SavingsAccountId = sourceAccount.Id,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            var creditTx = new Transaction
            {
                Id = Guid.NewGuid(),
                TransactionDate = DateTime.UtcNow,
                Amount = vm.Amount,
                TransactionType = "CRÉDITO",
                Origin = sourceAccount.AccountNumber,
                Beneficiary = destAccount.AccountNumber,
                Status = "APROBADA",
                SavingsAccountId = destAccount.Id,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            await _transactionProcessor.CreateTransactionAsync(debitTx);
            await _transactionProcessor.CreateTransactionAsync(creditTx);

            await SendTransferEmailsAsync(sourceAccount, destAccount, vm.Amount);

            return new ResponseDto { HasError = false };
        }

        // --- PAGO DE TARJETA DE CRÉDITO ---
        public async Task<ResponseDto> PayCreditCardAsync(CreditCardPaymentViewModel vm, Guid clientId)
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

            // Uso de Transaction Processor
            await _transactionProcessor.UpdateSavingsAccountBalanceAsync(sourceAccount.Id, effectiveAmount, isCredit: false);
            await _transactionProcessor.UpdateCreditCardDebtAsync(destCard.Id, effectiveAmount, isPayment: true);

            var debitTx = new Transaction
            {
                Id = Guid.NewGuid(),
                TransactionDate = DateTime.UtcNow,
                Amount = effectiveAmount,
                TransactionType = "DÉBITO",
                Origin = sourceAccount.AccountNumber,
                Beneficiary = destCard.CardNumber.Substring(destCard.CardNumber.Length - 4),
                Status = "APROBADA",
                SavingsAccountId = sourceAccount.Id,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };
            await _transactionProcessor.CreateTransactionAsync(debitTx);

            var userResponse = await _userQueriesService.GetByIdAsync(clientId);
            var user = userResponse.Data;
            try
            {
                var email = new EmailRequestDto
                {
                    To = user.Email,
                    Subject = $"Pago realizado a la tarjeta {destCard.CardNumber.Substring(destCard.CardNumber.Length - 4)}",
                    HtmlBody = $"Monto pagado: RD${effectiveAmount}<br/>Cuenta de origen terminada en: {sourceAccount.AccountNumber.Substring(sourceAccount.AccountNumber.Length - 4)}<br/>Fecha: {DateTime.Now:dd/MM/yyyy HH:mm:ss}"
                };
                await _emailService.SendAsync(email);
            }
            catch { }

            return new ResponseDto { HasError = false };
        }

        // --- PAGO DE PRÉSTAMO ---
        public async Task<ResponseDto> PayLoanAsync(LoanPaymentViewModel vm, Guid clientId)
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

            // 1. Debitar de cuenta
            await _transactionProcessor.UpdateSavingsAccountBalanceAsync(sourceAccount.Id, effectiveAmount, isCredit: false);

            // 2. Aplicar sistema de cascada a cuotas
            decimal remainingPayment = effectiveAmount;

            foreach (var quota in pendingQuotas)
            {
                if (remainingPayment <= 0) break;

                if (remainingPayment >= quota.PendingInstallmentAmount)
                {
                    remainingPayment -= quota.PendingInstallmentAmount;
                    await _transactionProcessor.UpdateAmortizationQuotaAsync(quota.Id, q =>
                    {
                        q.PendingInstallmentAmount = 0;
                        q.PaymentStatus = "Pagada";
                        q.IsLate = false;
                    });
                }
                else
                {
                    await _transactionProcessor.UpdateAmortizationQuotaAsync(quota.Id, q =>
                    {
                        q.PendingInstallmentAmount -= remainingPayment;
                        q.PaymentStatus = "Parcial";
                    });
                    remainingPayment = 0;
                }
            }

            // 3. Actualizar préstamo principal
            await _transactionProcessor.UpdateLoanPendingAmountAsync(destLoan.Id, effectiveAmount, isPayment: true);

            // 4. Registrar Transacción
            var debitTx = new Transaction
            {
                Id = Guid.NewGuid(),
                TransactionDate = DateTime.UtcNow,
                Amount = effectiveAmount,
                TransactionType = "DÉBITO",
                Origin = sourceAccount.AccountNumber,
                Beneficiary = destLoan.LoanNumber,
                Status = "APROBADA",
                SavingsAccountId = sourceAccount.Id,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };
            await _transactionProcessor.CreateTransactionAsync(debitTx);

            // 5. Correo
            var userR = await _userQueriesService.GetByIdAsync(clientId);
            var user = userR.Data;
            try
            {
                var email = new EmailRequestDto
                {
                    To = user.Email,
                    Subject = $"Pago realizado al préstamo {destLoan.LoanNumber}",
                    HtmlBody = $"Monto pagado: RD${effectiveAmount}<br/>Préstamo: {destLoan.LoanNumber}<br/>Cuenta origen: {sourceAccount.AccountNumber.Substring(sourceAccount.AccountNumber.Length - 4)}<br/>Fecha: {DateTime.Now:dd/MM/yyyy HH:mm:ss}"
                };
                await _emailService.SendAsync(email);
            }
            catch { }

            return new ResponseDto { HasError = false };
        }

        // --- TRANSACCIÓN A BENEFICIARIO ---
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

            return await ExpressTransferAsync(expressVm, clientId);
        }

        // ==========================================
        // TRANSFERENCIA ENTRE CUENTAS PROPIAS
        // ==========================================
        public async Task<ResponseDto> ValidateOwnTransferAsync(TransferViewModel vm, Guid clientId)
        {
            var response = new ResponseDto { HasError = false };

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var myAccounts = allAccounts.Where(a => a.ClientId == clientId && a.Status == "Activa").ToList();

            if (myAccounts.Count < 2)
                return Error("Debe tener al menos dos cuentas de ahorro activas para realizar una transferencia entre cuentas.");

            if (vm.SourceAccountId == vm.DestinationAccountId)
                return Error("La cuenta de origen y la cuenta de destino no pueden ser la misma.");

            var sourceAccount = myAccounts.FirstOrDefault(a => a.Id == vm.SourceAccountId);
            var destAccount = myAccounts.FirstOrDefault(a => a.Id == vm.DestinationAccountId);

            if (sourceAccount == null || destAccount == null)
                return Error("Una de las cuentas seleccionadas no es válida.");

            if (sourceAccount.Balance < vm.Amount)
                return Error("No dispone del monto requerido en la cuenta seleccionada.");

            response.Error = $"{sourceAccount.AccountNumber}|{destAccount.AccountNumber}";
            return response;
        }

        public async Task<ResponseDto> OwnTransferAsync(TransferViewModel vm, Guid clientId)
        {
            var validation = await ValidateOwnTransferAsync(vm, clientId);
            if (validation.HasError) return validation;

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var sourceAccount = allAccounts.First(a => a.Id == vm.SourceAccountId);
            var destAccount = allAccounts.First(a => a.Id == vm.DestinationAccountId);

            // Uso de Transaction Processor
            await _transactionProcessor.UpdateSavingsAccountBalanceAsync(sourceAccount.Id, vm.Amount, isCredit: false);
            await _transactionProcessor.UpdateSavingsAccountBalanceAsync(destAccount.Id, vm.Amount, isCredit: true);

            var debitTx = new Transaction
            {
                Id = Guid.NewGuid(),
                TransactionDate = DateTime.UtcNow,
                Amount = vm.Amount,
                TransactionType = "DÉBITO",
                Origin = sourceAccount.AccountNumber,
                Beneficiary = destAccount.AccountNumber,
                Status = "APROBADA",
                SavingsAccountId = sourceAccount.Id,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            var creditTx = new Transaction
            {
                Id = Guid.NewGuid(),
                TransactionDate = DateTime.UtcNow,
                Amount = vm.Amount,
                TransactionType = "CRÉDITO",
                Origin = sourceAccount.AccountNumber,
                Beneficiary = destAccount.AccountNumber,
                Status = "APROBADA",
                SavingsAccountId = destAccount.Id,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            await _transactionProcessor.CreateTransactionAsync(debitTx);
            await _transactionProcessor.CreateTransactionAsync(creditTx);

            var userR = await _userQueriesService.GetByIdAsync(clientId);
            var user = userR.Data;
            try
            {
                string sourceLast4 = sourceAccount.AccountNumber.Substring(sourceAccount.AccountNumber.Length - 4);
                string destLast4 = destAccount.AccountNumber.Substring(destAccount.AccountNumber.Length - 4);

                var email = new EmailRequestDto
                {
                    To = user.Email,
                    Subject = "Transferencia entre cuentas realizada",
                    HtmlBody = $"Hola {user.FirstName},<br/><br/>Se ha realizado una transferencia entre sus cuentas de ahorro.<br/><br/>" +
                               $"Cuenta origen terminada en: {sourceLast4}<br/>" +
                               $"Cuenta destino terminada en: {destLast4}<br/>" +
                               $"Monto transferido: RD${vm.Amount}<br/>" +
                               $"Fecha y hora: {DateTime.Now:dd/MM/yyyy HH:mm:ss}<br/><br/>" +
                               $"Si usted no reconoce esta operación, comuníquese con la entidad bancaria."
                };
                await _emailService.SendAsync(email);
            }
            catch { }

            return new ResponseDto { HasError = false };
        }

        private ResponseDto Error(string message) => new ResponseDto { HasError = true, Error = message };

        private async Task SendTransferEmailsAsync(SavingsAccount sourceAccount, SavingsAccount destAccount, decimal amount)
        {
            try
            {
                var sourceUserR = await _userQueriesService.GetByIdAsync(sourceAccount.ClientId);
                var destUserR = await _userQueriesService.GetByIdAsync(destAccount.ClientId);

                var sourceUser = sourceUserR.Data;
                var destUser = destUserR.Data;

                var emailToSender = new EmailRequestDto
                {
                    To = sourceUser.Email,
                    Subject = $"Transacción realizada a la cuenta {destAccount.AccountNumber.Substring(destAccount.AccountNumber.Length - 4)}",
                    HtmlBody = $"Monto: RD${amount}<br/>Fecha: {DateTime.Now:dd/MM/yyyy HH:mm:ss}<br/>Cuenta Destino: {destAccount.AccountNumber.Substring(destAccount.AccountNumber.Length - 4)}"
                };

                var emailToReceiver = new EmailRequestDto
                {
                    To = destUser.Email,
                    Subject = $"Transacción enviada desde la cuenta {sourceAccount.AccountNumber.Substring(sourceAccount.AccountNumber.Length - 4)}",
                    HtmlBody = $"Monto recibido: RD${amount}<br/>Fecha: {DateTime.Now:dd/MM/yyyy HH:mm:ss}<br/>Cuenta Origen: {sourceAccount.AccountNumber.Substring(sourceAccount.AccountNumber.Length - 4)}"
                };

                await _emailService.SendAsync(emailToSender);
                await _emailService.SendAsync(emailToReceiver);
            }
            catch { }
        }
    }
}