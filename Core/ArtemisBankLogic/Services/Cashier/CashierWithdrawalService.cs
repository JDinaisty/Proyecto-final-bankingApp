using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;

namespace ArtemisBankLogic.Services
{
    public class CashierWithdrawalService : ICashierWithdrawalService
    {
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericWriteRepository<SavingsAccount> _savingsWriteRepo;
        private readonly IGenericWriteRepository<Transaction> _transactionWriteRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IEmailService _emailService;

        public CashierWithdrawalService(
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

        public async Task<(bool HasError, string ErrorMessage, WithdrawalConfirmViewModel? Data)> ValidateWithdrawalAsync(WithdrawalViewModel vm)
        {
            if (vm.Amount <= 0)
                return (true, "El monto a retirar debe ser mayor que cero.", null);

            var accounts = await _savingsReadRepo.GetAllAsync();
            var account = accounts.FirstOrDefault(a => a.AccountNumber == vm.SourceAccountNumber && a.Status == "Activa");

            if (account == null)
                return (true, "El número de cuenta ingresado no corresponde a una cuenta válida.", null);

            if (account.Balance < vm.Amount)
                return (true, "El monto ingresado excede el saldo disponible de la cuenta.", null);

            var clientResponse = await _userQueriesService.GetByIdAsync(account.ClientId);

            if (clientResponse.HasError || clientResponse.Data == null)
                return (true, "No se pudo recuperar la información del propietario de la cuenta.", null);

            var client = clientResponse.Data;

            var data = new WithdrawalConfirmViewModel
            {
                AccountId = account.Id,
                AccountNumber = account.AccountNumber,
                OwnerName = $"{client.FirstName} {client.LastName}",
                Amount = vm.Amount,
                ClientEmail = client.Email
            };

            return (false, string.Empty, data);
        }

        public async Task<ResponseDto> ProcessWithdrawalAsync(WithdrawalConfirmViewModel vm, string cashierId)
        {
            var response = new ResponseDto { HasError = false };

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var account = allAccounts.FirstOrDefault(a => a.Id == vm.AccountId);

            if (account != null)
            {
                if (account.Balance < vm.Amount)
                {
                    return new ResponseDto { HasError = true, Error = "Fondos insuficientes para procesar la transacción." };
                }

                await _savingsWriteRepo.UpdateAsync(account.Id, a =>
                {
                    a.Balance -= vm.Amount;
                });

                Guid.TryParse(cashierId, out Guid cashierGuid);
                var transaction = new Transaction
                {
                    Id = Guid.NewGuid(),
                    TransactionDate = DateTime.UtcNow,
                    Amount = vm.Amount,
                    TransactionType = "DÉBITO",
                    Origin = account.AccountNumber,
                    Beneficiary = "RETIRO",
                    Status = "APROBADA",
                    CashierId = cashierGuid,
                    SavingsAccountId = account.Id,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                await _transactionWriteRepo.CreateAsync(transaction);
            }

            try
            {
                string last4Digits = vm.AccountNumber.Substring(Math.Max(0, vm.AccountNumber.Length - 4));
                string subject = $"Retiro realizado desde su cuenta {last4Digits}";
                string body = $@"
                    <h3>Retiro realizado desde su cuenta {last4Digits}</h3>
                    <p>Hola <strong>{vm.OwnerName}</strong>,</p>
                    <p>Se ha realizado un retiro desde su cuenta terminada en <strong>{last4Digits}</strong>.</p>
                    <p><strong>Monto retirado:</strong> RD${vm.Amount:N2}</p>
                    <p><strong>Fecha y hora:</strong> {DateTime.Now:dd/MM/yyyy hh:mm:ss tt}</p>
                    <p><i>Si usted no reconoce esta operación, comuníquese con la entidad bancaria.</i></p>";

                await _emailService.SendAsync(new EmailRequestDto
                {
                    To = vm.ClientEmail,
                    Subject = subject,
                    HtmlBody = body
                });

                response.Error = "Retiro procesado exitosamente.";
            }
            catch
            {
                response.Error = "El retiro fue realizado correctamente, pero no fue posible enviar el correo de notificación.";
            }

            return response;
        }
    }
}