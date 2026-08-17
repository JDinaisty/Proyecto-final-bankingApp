using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using System.Security.Principal;

namespace ArtemisBankLogic.Services
{
    public class CashierTransactionService : ICashierTransactionService
    {
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericWriteRepository<SavingsAccount> _savingsWriteRepo;
        private readonly IGenericWriteRepository<Transaction> _transactionWriteRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IEmailService _emailService;
        private readonly IGenericReadRepository<CreditCard> _creditCardReadRepo;
        private readonly IGenericWriteRepository<CreditCard> _creditCardWriteRepo;

        public CashierTransactionService(
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericWriteRepository<SavingsAccount> savingsWriteRepo,
            IGenericWriteRepository<Transaction> transactionWriteRepo,
            IUserQueriesService userQueriesService,
            IEmailService emailService,
            IGenericReadRepository<CreditCard> creditCardReadRepo,
            IGenericWriteRepository<CreditCard> creditCardWriteRepo)
        {
            _savingsReadRepo = savingsReadRepo;
            _savingsWriteRepo = savingsWriteRepo;
            _transactionWriteRepo = transactionWriteRepo;
            _userQueriesService = userQueriesService;
            _emailService = emailService;
            _creditCardReadRepo = creditCardReadRepo;
            _creditCardWriteRepo = creditCardWriteRepo;
        }
        public async Task<(bool HasError, string ErrorMessage, DepositConfirmViewModel? Data)> ValidateDepositAsync(DepositViewModel vm)
        {
            if (vm.Amount <= 0)
                return (true, "El monto a depositar debe ser mayor que cero.", null);

            var accounts = await _savingsReadRepo.GetAllAsync();
            var account = accounts.FirstOrDefault(a => a.AccountNumber == vm.DestinationAccountNumber && a.Status == "Activa");

            if (account == null)
                return (true, "El número de cuenta ingresado no corresponde a una cuenta válida.", null);

            var clientResponse = await _userQueriesService.GetByIdAsync(account.ClientId);
            var client = clientResponse.Data;

            var data = new DepositConfirmViewModel
            {
                AccountId = account.Id,
                AccountNumber = account.AccountNumber,
                OwnerName = $"{client.FirstName} {client.LastName}",
                Amount = vm.Amount,
                ClientEmail = client.Email
            };

            return (false, string.Empty, data);
        }

        public async Task<ResponseDto> ProcessDepositAsync(DepositConfirmViewModel vm, string cashierId)
        {
            var response = new ResponseDto { HasError = false };

            // 1. Actualizar balance de la cuenta destino
            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var account = allAccounts.FirstOrDefault(a => a.Id == vm.AccountId);

            if (account != null)
            {
                // CORREGIDO: Usando la expresión lambda (Action) que pide tu arquitectura
                await _savingsWriteRepo.UpdateAsync(account.Id, a =>
                {
                    a.Balance += vm.Amount;
                });

                // 2. Registrar la transacción
                Guid.TryParse(cashierId, out Guid cashierGuid);
                var transaction = new Transaction
                {
                    TransactionDate = DateTime.UtcNow,
                    Amount = vm.Amount,
                    TransactionType = "CRÉDITO",
                    Origin = "DEPÓSITO",
                    Beneficiary = vm.AccountNumber,
                    Status = "APROBADA",
                    CashierId = cashierGuid,
                    SavingsAccountId = account.Id
                };

                await _transactionWriteRepo.CreateAsync(transaction);
            }

            // 3. Enviar correo al cliente
            try
            {
                string last4Digits = vm.AccountNumber.Substring(vm.AccountNumber.Length - 4);
                string subject = $"Depósito realizado a su cuenta {last4Digits}";
                string body = $@"
                    <h3>Depósito realizado a su cuenta {last4Digits}</h3>
                    <p>Hola <strong>{vm.OwnerName}</strong>,</p>
                    <p>Se ha realizado un depósito a su cuenta terminada en <strong>{last4Digits}</strong>.</p>
                    <p><strong>Monto depositado:</strong> RD${vm.Amount:N2}</p>
                    <p><strong>Fecha y hora:</strong> {DateTime.Now:dd/MM/yyyy hh:mm:ss tt}</p>
                    <p><i>Si usted no reconoce esta operación, comuníquese con la entidad bancaria.</i></p>";

                await _emailService.SendAsync(new EmailRequestDto
                {
                    To = vm.ClientEmail,
                    Subject = subject,
                    HtmlBody = body
                });

                response.Error = "Depósito realizado exitosamente.";
            }
            catch
            {
                response.Error = "El depósito fue realizado correctamente, pero no fue posible enviar el correo de notificación.";
            }

            return response;
        }
        public async Task<(bool HasError, string ErrorMessage, CashierCreditCardPaymentConfirmViewModel? Data)> ValidateCreditCardPaymentAsync(CashierCreditCardPaymentViewModel vm)
        {
            if (vm.Amount <= 0)
                return (true, "El monto a pagar debe ser mayor que cero.", null);

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var account = allAccounts.FirstOrDefault(a => a.AccountNumber == vm.SourceAccountNumber && a.Status == "Activa");

            if (account == null)
                return (true, "El número de cuenta ingresado no corresponde a una cuenta válida.", null);

            var allCards = await _creditCardReadRepo.GetAllAsync();
            var card = allCards.FirstOrDefault(c => c.CardNumber == vm.CreditCardNumber && c.Status == "Activa");

            if (card == null)
                return (true, "El número de tarjeta ingresado no corresponde a una tarjeta válida.", null);

            if (card.CurrentDebt <= 0)
                return (true, "La tarjeta seleccionada no tiene deuda pendiente.", null);

            // REGLA: Calcular el monto efectivo para evitar sobrepagos
            decimal effectiveAmount = Math.Min(vm.Amount, card.CurrentDebt);

            if (account.Balance < effectiveAmount)
                return (true, "El monto ingresado excede el saldo disponible de la cuenta.", null);

            var sourceClientResponse = await _userQueriesService.GetByIdAsync(account.ClientId);
            var cardClientResponse = await _userQueriesService.GetByIdAsync(card.ClientId);

            var sourceClient = sourceClientResponse.Data; // <--- Extraemos el Data
            var cardClient = cardClientResponse.Data;

            var data = new CashierCreditCardPaymentConfirmViewModel
            {
                SourceAccountId = account.Id,
                CreditCardId = card.Id,
                SourceOwnerName = $"{sourceClient.FirstName} {sourceClient.LastName}",
                SourceAccountNumber = account.AccountNumber,
                CardOwnerName = $"{cardClient.FirstName} {cardClient.LastName}",
                CardLastFourDigits = card.CardNumber.Substring(card.CardNumber.Length - 4),
                EnteredAmount = vm.Amount,
                EffectiveAmount = effectiveAmount,
                SourceOwnerEmail = sourceClient.Email,
                CardOwnerEmail = cardClient.Email
            };

            return (false, string.Empty, data);
        }

        public async Task<ResponseDto> ProcessCreditCardPaymentAsync(CashierCreditCardPaymentConfirmViewModel vm, string cashierId)
        {
            var response = new ResponseDto { HasError = false };

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var account = allAccounts.FirstOrDefault(a => a.Id == vm.SourceAccountId);

            var allCards = await _creditCardReadRepo.GetAllAsync();
            var card = allCards.FirstOrDefault(c => c.Id == vm.CreditCardId);

            if (account != null && card != null)
            {
                // 1. Debitar de la cuenta de ahorro
                await _savingsWriteRepo.UpdateAsync(account.Id, a => { a.Balance -= vm.EffectiveAmount; });

                // 2. Reducir deuda de la tarjeta
                await _creditCardWriteRepo.UpdateAsync(card.Id, c => { c.CurrentDebt -= vm.EffectiveAmount; });

                // 3. Registrar transacción DÉBITO
                Guid.TryParse(cashierId, out Guid cashierGuid);
                var transaction = new Transaction
                {
                    TransactionDate = DateTime.UtcNow,
                    Amount = vm.EffectiveAmount,
                    TransactionType = "DÉBITO",
                    Origin = vm.SourceAccountNumber,
                    Beneficiary = vm.CardLastFourDigits,
                    Status = "APROBADA",
                    CashierId = cashierGuid,
                    SavingsAccountId = account.Id
                };
                await _transactionWriteRepo.CreateAsync(transaction);
            }

            // 4. Enviar correos
            try
            {
                string last4Account = vm.SourceAccountNumber.Substring(vm.SourceAccountNumber.Length - 4);
                string subject = $"Pago realizado a la tarjeta {vm.CardLastFourDigits}";
                string bodyTemplate = $@"
                    <h3>Pago realizado a la tarjeta {vm.CardLastFourDigits}</h3>
                    <p>Hola <strong>{{0}}</strong>,</p>
                    <p>Se ha realizado un pago a la tarjeta de crédito terminada en <strong>{vm.CardLastFourDigits}</strong>.</p>
                    <p><strong>Monto pagado:</strong> RD${vm.EffectiveAmount:N2}</p>
                    <p><strong>Cuenta origen terminada en:</strong> {last4Account}</p>
                    <p><strong>Fecha y hora:</strong> {DateTime.Now:dd/MM/yyyy hh:mm:ss tt}</p>
                    <p><i>Si usted no reconoce esta operación, comuníquese con la entidad bancaria.</i></p>";

                // Correo al dueño de la tarjeta
                await _emailService.SendAsync(new EmailRequestDto
                {
                    To = vm.CardOwnerEmail,
                    Subject = subject,
                    HtmlBody = string.Format(bodyTemplate, vm.CardOwnerName)
                });

                // REGLA: Si el dueño de la cuenta es diferente, también se le envía un correo
                if (vm.CardOwnerEmail != vm.SourceOwnerEmail)
                {
                    await _emailService.SendAsync(new EmailRequestDto
                    {
                        To = vm.SourceOwnerEmail,
                        Subject = subject,
                        HtmlBody = string.Format(bodyTemplate, vm.SourceOwnerName)
                    });
                }

                response.Error = "Pago procesado exitosamente.";
            }
            catch
            {
                response.Error = "El pago fue realizado correctamente, pero no fue posible enviar el correo de notificación.";
            }

            return response;
        }
        // --- NUEVA LÓGICA DE TRANSACCIÓN A TERCEROS ---
        public async Task<(bool HasError, string ErrorMessage, CashierThirdPartyTransferConfirmViewModel? Data)> ValidateThirdPartyTransferAsync(CashierThirdPartyTransferViewModel vm)
        {
            if (vm.Amount <= 0)
                return (true, "El monto de la transacción debe ser mayor que cero.", null);

            if (vm.SourceAccountNumber == vm.DestinationAccountNumber)
                return (true, "La cuenta origen y la cuenta destino no pueden ser la misma.", null);

            var allAccounts = await _savingsReadRepo.GetAllAsync();

            var sourceAccount = allAccounts.FirstOrDefault(a => a.AccountNumber == vm.SourceAccountNumber && a.Status == "Activa");
            if (sourceAccount == null)
                return (true, "El número de cuenta origen ingresado no corresponde a una cuenta válida.", null);

            var destinationAccount = allAccounts.FirstOrDefault(a => a.AccountNumber == vm.DestinationAccountNumber && a.Status == "Activa");
            if (destinationAccount == null)
                return (true, "El número de cuenta destino ingresado no corresponde a una cuenta válida.", null);

            if (sourceAccount.Balance < vm.Amount)
                return (true, "El monto ingresado excede el saldo disponible de la cuenta.", null);

            var sourceClientResponse = await _userQueriesService.GetByIdAsync(sourceAccount.ClientId);
            var destClientResponse = await _userQueriesService.GetByIdAsync(destinationAccount.ClientId);

            var sourceClient = sourceClientResponse.Data; // <--- Extraemos el Data
            var destClient = destClientResponse.Data;

            var data = new CashierThirdPartyTransferConfirmViewModel
            {
                SourceAccountId = sourceAccount.Id,
                DestinationAccountId = destinationAccount.Id,
                SourceOwnerName = $"{sourceClient.FirstName} {sourceClient.LastName}",
                SourceAccountNumber = sourceAccount.AccountNumber,
                DestinationOwnerName = $"{destClient.FirstName} {destClient.LastName}",
                DestinationAccountNumber = destinationAccount.AccountNumber,
                Amount = vm.Amount,
                SourceOwnerEmail = sourceClient.Email,
                DestinationOwnerEmail = destClient.Email
            };

            return (false, string.Empty, data);
        }

        public async Task<ResponseDto> ProcessThirdPartyTransferAsync(CashierThirdPartyTransferConfirmViewModel vm, string cashierId)
        {
            var response = new ResponseDto { HasError = false };

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var sourceAccount = allAccounts.FirstOrDefault(a => a.Id == vm.SourceAccountId);
            var destAccount = allAccounts.FirstOrDefault(a => a.Id == vm.DestinationAccountId);

            if (sourceAccount != null && destAccount != null)
            {
                // 1. Actualizar balances cruzados
                await _savingsWriteRepo.UpdateAsync(sourceAccount.Id, a => { a.Balance -= vm.Amount; });
                await _savingsWriteRepo.UpdateAsync(destAccount.Id, a => { a.Balance += vm.Amount; });

                Guid.TryParse(cashierId, out Guid cashierGuid);

                // 2. Registrar DÉBITO en la cuenta origen
                var debitTransaction = new Transaction
                {
                    TransactionDate = DateTime.UtcNow,
                    Amount = vm.Amount,
                    TransactionType = "DÉBITO",
                    Origin = vm.SourceAccountNumber,
                    Beneficiary = vm.DestinationAccountNumber,
                    Status = "APROBADA",
                    CashierId = cashierGuid,
                    SavingsAccountId = sourceAccount.Id
                };
                await _transactionWriteRepo.CreateAsync(debitTransaction);

                // 3. Registrar CRÉDITO en la cuenta destino
                var creditTransaction = new Transaction
                {
                    TransactionDate = DateTime.UtcNow,
                    Amount = vm.Amount,
                    TransactionType = "CRÉDITO",
                    Origin = vm.SourceAccountNumber,
                    Beneficiary = vm.DestinationAccountNumber,
                    Status = "APROBADA",
                    CashierId = cashierGuid,
                    SavingsAccountId = destAccount.Id
                };
                await _transactionWriteRepo.CreateAsync(creditTransaction);
            }

            // 4. Enviar los dos correos
            try
            {
                string last4Source = vm.SourceAccountNumber.Substring(vm.SourceAccountNumber.Length - 4);
                string last4Dest = vm.DestinationAccountNumber.Substring(vm.DestinationAccountNumber.Length - 4);

                // Correo 1: Para el dueño de la cuenta origen
                string subjectOrigin = $"Transacción realizada a la cuenta {last4Dest}";
                string bodyOrigin = $@"
                    <h3>Transacción realizada a la cuenta {last4Dest}</h3>
                    <p>Hola <strong>{vm.SourceOwnerName}</strong>,</p>
                    <p>Se ha realizado un envío de dinero hacia otra cuenta.</p>
                    <p><strong>Monto transferido:</strong> RD${vm.Amount:N2}</p>
                    <p><strong>Cuenta origen terminada en:</strong> {last4Source}</p>
                    <p><strong>Cuenta destino terminada en:</strong> {last4Dest}</p>
                    <p><strong>Fecha y hora:</strong> {DateTime.Now:dd/MM/yyyy hh:mm:ss tt}</p>";

                await _emailService.SendAsync(new EmailRequestDto { To = vm.SourceOwnerEmail, Subject = subjectOrigin, HtmlBody = bodyOrigin });

                // Correo 2: Para el dueño de la cuenta destino
                string subjectDest = $"Transacción enviada desde la cuenta {last4Source}";
                string bodyDest = $@"
                    <h3>Transacción enviada desde la cuenta {last4Source}</h3>
                    <p>Hola <strong>{vm.DestinationOwnerName}</strong>,</p>
                    <p>Ha recibido una transacción desde otra cuenta.</p>
                    <p><strong>Monto recibido:</strong> RD${vm.Amount:N2}</p>
                    <p><strong>Cuenta origen terminada en:</strong> {last4Source}</p>
                    <p><strong>Cuenta destino terminada en:</strong> {last4Dest}</p>
                    <p><strong>Fecha y hora:</strong> {DateTime.Now:dd/MM/yyyy hh:mm:ss tt}</p>";

                await _emailService.SendAsync(new EmailRequestDto { To = vm.DestinationOwnerEmail, Subject = subjectDest, HtmlBody = bodyDest });

                response.Error = "Transacción realizada exitosamente.";
            }
            catch
            {
                response.Error = "La transacción fue realizada correctamente, pero no fue posible enviar una o más notificaciones por correo.";
            }

            return response;
        }
    }
}