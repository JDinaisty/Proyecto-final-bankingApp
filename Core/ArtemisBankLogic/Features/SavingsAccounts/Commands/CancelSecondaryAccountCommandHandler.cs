using MediatR;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using ArtemisBankLogic.DTOs.General;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Features.SavingsAccounts.Commands
{
    public class CancelSecondaryAccountCommandHandler : IRequestHandler<CancelSecondaryAccountCommand, ResponseDto>
    {
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericWriteRepository<SavingsAccount> _savingsWriteRepo;
        private readonly IGenericWriteRepository<Transaction> _transactionWriteRepo;

        public CancelSecondaryAccountCommandHandler(
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericWriteRepository<SavingsAccount> savingsWriteRepo,
            IGenericWriteRepository<Transaction> transactionWriteRepo)
        {
            _savingsReadRepo = savingsReadRepo;
            _savingsWriteRepo = savingsWriteRepo;
            _transactionWriteRepo = transactionWriteRepo;
        }

        public async Task<ResponseDto> Handle(CancelSecondaryAccountCommand request, CancellationToken cancellationToken)
        {
            var response = new ResponseDto { HasError = false };

            var allAccounts = await _savingsReadRepo.GetAllAsync();

            // 1. Validar si la cuenta existe
            var targetAccount = allAccounts.FirstOrDefault(a => a.AccountNumber == request.AccountNumber);
            if (targetAccount == null)
            {
                response.HasError = true;
                response.Error = "NOT_FOUND"; // Para que el controller lance 404
                return response;
            }

            // 2. Validar reglas de negocio
            if (targetAccount.Status == "Cancelada")
            {
                response.HasError = true;
                response.Error = "La cuenta seleccionada ya se encuentra cancelada.";
                return response;
            }

            if (targetAccount.Type == "Principal")
            {
                response.HasError = true;
                response.Error = "Las cuentas principales no pueden ser canceladas.";
                return response;
            }

            // 3. Buscar la cuenta principal del cliente
            var mainAccount = allAccounts.FirstOrDefault(a => a.ClientId == targetAccount.ClientId && a.Type == "Principal" && a.Status == "Activa");
            if (mainAccount == null)
            {
                response.HasError = true;
                response.Error = "No es posible cancelar la cuenta porque el cliente no tiene una cuenta principal activa para recibir los fondos.";
                return response;
            }

            // 4. Transferir balance si es mayor a cero
            if (targetAccount.Balance > 0)
            {
                decimal amountToTransfer = targetAccount.Balance;

                // DÉBITO en la cuenta que se cancela
                var debitTrans = new Transaction
                {
                    TransactionDate = DateTime.UtcNow,
                    Amount = amountToTransfer,
                    TransactionType = "DÉBITO",
                    Origin = targetAccount.AccountNumber,
                    Beneficiary = mainAccount.AccountNumber,
                    Status = "APROBADA",
                    SavingsAccountId = targetAccount.Id
                };
                await _transactionWriteRepo.CreateAsync(debitTrans);

                // CRÉDITO en la cuenta principal
                var creditTrans = new Transaction
                {
                    TransactionDate = DateTime.UtcNow,
                    Amount = amountToTransfer,
                    TransactionType = "CRÉDITO",
                    Origin = targetAccount.AccountNumber,
                    Beneficiary = mainAccount.AccountNumber,
                    Status = "APROBADA",
                    SavingsAccountId = mainAccount.Id
                };
                await _transactionWriteRepo.CreateAsync(creditTrans);

                // Actualizar balances
                await _savingsWriteRepo.UpdateAsync(mainAccount.Id, a => a.Balance += amountToTransfer);
                await _savingsWriteRepo.UpdateAsync(targetAccount.Id, a => a.Balance = 0);
            }

            // 5. Cancelar la cuenta
            await _savingsWriteRepo.UpdateAsync(targetAccount.Id, a => a.Status = "Cancelada");

            return response;
        }
    }
}