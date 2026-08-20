using Application.Interfaces.Generics;
using ArtemisBankLogic.Interfaces.Services;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Services
{
    public class TransactionProcessingService : ITransactionProcessingService
    {
        private readonly IGenericWriteRepository<Transaction> _transactionWriteRepo;
        private readonly IGenericWriteRepository<SavingsAccount> _savingsWriteRepo;
        private readonly IGenericWriteRepository<CreditCard> _creditCardWriteRepo;
        private readonly IGenericWriteRepository<Loan> _loanWriteRepo;
        private readonly IGenericWriteRepository<Consumption> _consumptionWriteRepo;
        private readonly IGenericWriteRepository<AmortizationQuota> _quotaWriteRepo;
        private readonly ILogger<TransactionProcessingService> _logger;

        public TransactionProcessingService(
            IGenericWriteRepository<Transaction> transactionWriteRepo,
            IGenericWriteRepository<SavingsAccount> savingsWriteRepo,
            IGenericWriteRepository<CreditCard> creditCardWriteRepo,
            IGenericWriteRepository<Loan> loanWriteRepo,
            IGenericWriteRepository<Consumption> consumptionWriteRepo,
            IGenericWriteRepository<AmortizationQuota> quotaWriteRepo,
            ILogger<TransactionProcessingService> logger)
        {
            _transactionWriteRepo = transactionWriteRepo;
            _savingsWriteRepo = savingsWriteRepo;
            _creditCardWriteRepo = creditCardWriteRepo;
            _loanWriteRepo = loanWriteRepo;
            _consumptionWriteRepo = consumptionWriteRepo;
            _quotaWriteRepo = quotaWriteRepo;
            _logger = logger;
        }

        public async Task CreateTransactionAsync(Transaction transaction)
        {
            await _transactionWriteRepo.CreateAsync(transaction);
            _logger.LogInformation("Transacción registrada. ID: {Id} - Tipo: {Type} - Monto: {Amount} - Estado: {Status}",
                transaction.Id, transaction.TransactionType, transaction.Amount, transaction.Status);
        }

        public async Task CreateSavingsAccountAsync(SavingsAccount account)
        {
            await _savingsWriteRepo.CreateAsync(account);
            _logger.LogInformation("Cuenta de ahorro {AccountNumber} (Tipo: {Type}) creada para el cliente {ClientId}.",
                account.AccountNumber, account.Type, account.ClientId);
        }

        public async Task UpdateSavingsAccountBalanceAsync(Guid accountId, decimal amount, bool isCredit)
        {
            await _savingsWriteRepo.UpdateAsync(accountId, a =>
            {
                if (isCredit)
                    a.Balance += amount;
                else
                    a.Balance -= amount;
            });
            _logger.LogInformation("Balance actualizado para cuenta {AccountId}. Monto: {Amount}. Tipo de impacto: {Type}",
                accountId, amount, isCredit ? "Crédito" : "Débito");
        }

        public async Task CancelSavingsAccountAsync(Guid accountId)
        {
            await _savingsWriteRepo.UpdateAsync(accountId, a =>
            {
                a.Balance = 0;
                a.Status = "Cancelada";
            });
            _logger.LogInformation("Estado actualizado a 'Cancelada' para la cuenta de ahorro con ID: {AccountId}.", accountId);
        }

        public async Task UpdateCreditCardDebtAsync(Guid cardId, decimal amount, bool isPayment)
        {
            await _creditCardWriteRepo.UpdateAsync(cardId, c =>
            {
                if (isPayment)
                    c.CurrentDebt -= amount;
                else
                    c.CurrentDebt += amount; // Para consumos o avances
            });
            _logger.LogInformation("Deuda de tarjeta de crédito {CardId} actualizada. Monto impactado: {Amount}. Tipo de impacto: {Type}",
                cardId, amount, isPayment ? "Pago" : "Consumo/Avance");
        }

        public async Task CreateConsumptionAsync(Consumption consumption)
        {
            await _consumptionWriteRepo.CreateAsync(consumption);
            _logger.LogInformation("Consumo registrado para la tarjeta {CardId}. Comercio: {Commerce}. Monto: {Amount}. Estado: {Status}.",
                consumption.CreditCardId, consumption.CommerceName, consumption.Amount, consumption.Status);
        }

        public async Task CreateLoanAsync(Loan loan)
        {
            await _loanWriteRepo.CreateAsync(loan);
            _logger.LogInformation("Préstamo registrado en el sistema. ID Préstamo: {LoanId}. Cliente: {ClientId}.",
                loan.Id, loan.ClientId);
        }

        public async Task UpdateLoanPendingAmountAsync(Guid loanId, decimal amount, bool isPayment)
        {
            await _loanWriteRepo.UpdateAsync(loanId, l =>
            {
                if (isPayment)
                {
                    l.PendingAmount -= amount;
                    if (l.PendingAmount <= 0) l.Status = "Completado";
                }
                else
                {
                    l.PendingAmount += amount;
                }
            });
            _logger.LogInformation("Monto pendiente actualizado para el préstamo {LoanId}. Monto impactado: {Amount}. Es pago: {IsPayment}",
                loanId, amount, isPayment);
        }

        public async Task UpdateLoanInterestRateAsync(Guid loanId, decimal newRate, decimal newPendingAmount)
        {
            await _loanWriteRepo.UpdateAsync(loanId, l =>
            {
                l.AnnualInterestRate = newRate;
                l.PendingAmount = newPendingAmount;
            });
            _logger.LogInformation("Tasa de interés actualizada en base de datos para el préstamo {LoanId}. Nueva Tasa: {Rate}%.",
                loanId, newRate);
        }

        public async Task UpdateAmortizationQuotaAsync(Guid quotaId, Action<AmortizationQuota> updateAction)
        {
            await _quotaWriteRepo.UpdateAsync(quotaId, updateAction);
            _logger.LogInformation("Cuota de amortización {QuotaId} actualizada.", quotaId);
        }
    }
}