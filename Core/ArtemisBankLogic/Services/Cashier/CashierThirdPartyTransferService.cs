using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;

namespace ArtemisBankLogic.Services.Cashier
{
    public class CashierThirdPartyTransferService : ICashierThirdPartyTransferService
    {
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericWriteRepository<SavingsAccount> _savingsWriteRepo;
        private readonly IGenericWriteRepository<Transaction> _transactionWriteRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IEmailService _emailService;

        public CashierThirdPartyTransferService(
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericWriteRepository<SavingsAccount> savingsWriteRepo,
            IGenericWriteRepository<Transaction> transactionWriteRepo,
            IUserQueriesService userQueriesService,
            IEmailService emailService)
        {
            _savingsReadRepo = savingsReadRepo;
            _savingsWriteRepo = savingsWriteRepo;
            _transactionWriteRepo = transactionWriteRepo;
            _userQueriesService = userQueriesService;
            _emailService = emailService;
        }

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

            var sourceClient = sourceClientResponse.Data;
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
                await _savingsWriteRepo.UpdateAsync(sourceAccount.Id, a => { a.Balance -= vm.Amount; });
                await _savingsWriteRepo.UpdateAsync(destAccount.Id, a => { a.Balance += vm.Amount; });

                Guid.TryParse(cashierId, out Guid cashierGuid);

                var debitTransaction = new Transaction
                {
                    Id = Guid.NewGuid(),
                    TransactionDate = DateTime.UtcNow,
                    Amount = vm.Amount,
                    TransactionType = "DÉBITO",
                    Origin = vm.SourceAccountNumber,
                    Beneficiary = vm.DestinationAccountNumber,
                    Status = "APROBADA",
                    CashierId = cashierGuid,
                    SavingsAccountId = sourceAccount.Id,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };
                await _transactionWriteRepo.CreateAsync(debitTransaction);

                var creditTransaction = new Transaction
                {
                    Id = Guid.NewGuid(),
                    TransactionDate = DateTime.UtcNow,
                    Amount = vm.Amount,
                    TransactionType = "CRÉDITO",
                    Origin = vm.SourceAccountNumber,
                    Beneficiary = vm.DestinationAccountNumber,
                    Status = "APROBADA",
                    CashierId = cashierGuid,
                    SavingsAccountId = destAccount.Id,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };
                await _transactionWriteRepo.CreateAsync(creditTransaction);
            }

            try
            {
                string last4Source = vm.SourceAccountNumber.Substring(Math.Max(0, vm.SourceAccountNumber.Length - 4));
                string last4Dest = vm.DestinationAccountNumber.Substring(Math.Max(0, vm.DestinationAccountNumber.Length - 4));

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