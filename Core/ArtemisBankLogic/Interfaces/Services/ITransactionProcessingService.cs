using Core.Domain.Entities;
using System;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Interfaces.Services
{
    public interface ITransactionProcessingService
    {
        // Transacciones Generales
        Task CreateTransactionAsync(Transaction transaction);

        // Cuentas de Ahorro
        Task CreateSavingsAccountAsync(SavingsAccount account);
        Task UpdateSavingsAccountBalanceAsync(Guid accountId, decimal amount, bool isCredit);
        Task CancelSavingsAccountAsync(Guid accountId);

        // Tarjetas de Crédito y Consumos
        Task UpdateCreditCardDebtAsync(Guid cardId, decimal amount, bool isPayment);
        Task CreateConsumptionAsync(Consumption consumption);

        // Préstamos y Cuotas
        Task CreateLoanAsync(Loan loan);
        Task UpdateLoanPendingAmountAsync(Guid loanId, decimal amount, bool isPayment);
        Task UpdateLoanInterestRateAsync(Guid loanId, decimal newRate, decimal newPendingAmount);
        Task UpdateAmortizationQuotaAsync(Guid quotaId, Action<AmortizationQuota> updateAction);
    }
}