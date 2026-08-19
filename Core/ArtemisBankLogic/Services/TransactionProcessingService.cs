using Application.Interfaces.Generics;
using ArtemisBankLogic.Interfaces.Services;
using Core.Domain.Entities;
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

        public TransactionProcessingService(
            IGenericWriteRepository<Transaction> transactionWriteRepo,
            IGenericWriteRepository<SavingsAccount> savingsWriteRepo,
            IGenericWriteRepository<CreditCard> creditCardWriteRepo,
            IGenericWriteRepository<Loan> loanWriteRepo,
            IGenericWriteRepository<Consumption> consumptionWriteRepo,
            IGenericWriteRepository<AmortizationQuota> quotaWriteRepo)
        {
            _transactionWriteRepo = transactionWriteRepo;
            _savingsWriteRepo = savingsWriteRepo;
            _creditCardWriteRepo = creditCardWriteRepo;
            _loanWriteRepo = loanWriteRepo;
            _consumptionWriteRepo = consumptionWriteRepo;
            _quotaWriteRepo = quotaWriteRepo;
        }

        public async Task CreateTransactionAsync(Transaction transaction)
        {
            await _transactionWriteRepo.CreateAsync(transaction);
        }

        public async Task CreateSavingsAccountAsync(SavingsAccount account)
        {
            await _savingsWriteRepo.CreateAsync(account);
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
        }

        public async Task CancelSavingsAccountAsync(Guid accountId)
        {
            await _savingsWriteRepo.UpdateAsync(accountId, a =>
            {
                a.Balance = 0;
                a.Status = "Cancelada";
            });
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
        }

        public async Task CreateConsumptionAsync(Consumption consumption)
        {
            await _consumptionWriteRepo.CreateAsync(consumption);
        }

        public async Task CreateLoanAsync(Loan loan)
        {
            await _loanWriteRepo.CreateAsync(loan);
        }

        public async Task UpdateLoanPendingAmountAsync(Guid loanId, decimal amount, bool isPayment)
        {
            await _loanWriteRepo.UpdateAsync(loanId, l =>
            {
                if (isPayment)
                {
                    l.PendingAmount -= amount;
                    if (l.PendingAmount <= 0) l.Status = "Completado"; // El documento dice Completado o Saldado
                }
                else
                {
                    l.PendingAmount += amount;
                }
            });
        }

        public async Task UpdateLoanInterestRateAsync(Guid loanId, decimal newRate, decimal newPendingAmount)
        {
            await _loanWriteRepo.UpdateAsync(loanId, l =>
            {
                l.AnnualInterestRate = newRate;
                l.PendingAmount = newPendingAmount;
            });
        }

        public async Task UpdateAmortizationQuotaAsync(Guid quotaId, Action<AmortizationQuota> updateAction)
        {
            await _quotaWriteRepo.UpdateAsync(quotaId, updateAction);
        }
    }
}