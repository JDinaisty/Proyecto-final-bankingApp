using Application.Interfaces.Generics;
using ArtemisBankLogic.ViewModels.DashboardVM;
using Core.Application.Interfaces.Identity;
using Core.Application.Interfaces.Services;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Services.Admin
{
    public class DashboardService : IDashboardService
    {
        private readonly IGenericReadRepository<Transaction> _transactionRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IGenericReadRepository<SavingsAccount> _savingsAccountRepo;
        private readonly IGenericReadRepository<Loan> _loanRepo;
        private readonly IGenericReadRepository<CreditCard> _creditCardRepo;
        private readonly ILogger<DashboardService> _logger;

        public DashboardService(
            IGenericReadRepository<Transaction> transactionRepo,
            IUserQueriesService userQueriesService,
            IGenericReadRepository<SavingsAccount> savingsAccountRepo,
            IGenericReadRepository<Loan> loanRepo,
            IGenericReadRepository<CreditCard> creditCardRepo,
            ILogger<DashboardService> logger)
        {
            _transactionRepo = transactionRepo;
            _userQueriesService = userQueriesService;
            _savingsAccountRepo = savingsAccountRepo;
            _loanRepo = loanRepo;
            _creditCardRepo = creditCardRepo;
            _logger = logger;
        }

        public async Task<AdminDashboardViewModel> GetAdminDashboardAsync()
        {
            try
            {
                var today = DateTime.Today;

                var allTransactions = await _transactionRepo.GetAllAsync();
                var allPayments = allTransactions
                    .Where(t => t.Status == "APROBADA" &&
                                t.TransactionType == "DÉBITO" &&
                                t.Beneficiary != "RETIRO")
                    .ToList();

                var activeClientsR = await _userQueriesService.GetUsersByRoleAsync("Cliente", true);
                var inactiveClientsR = await _userQueriesService.GetUsersByRoleAsync("Cliente", false);

                var activeClients = activeClientsR.Data;
                var inactiveClients = inactiveClientsR.Data;

                var savingsAccounts = await _savingsAccountRepo.GetAllAsync();
                var activeSavings = savingsAccounts.Where(s => s.Status == "Activa").ToList();

                var loans = await _loanRepo.GetAllAsync();
                var activeLoans = loans.Where(l => l.Status == "Activo").ToList();

                var creditCards = await _creditCardRepo.GetAllAsync();
                var activeCreditCards = creditCards.Where(c => c.Status == "Activa").ToList();

                decimal averageDebt = 0;
                if (activeClients != null && activeClients.Count > 0)
                {
                    decimal totalLoanDebt = activeLoans.Sum(l => l.PendingAmount);
                    decimal totalCreditCardDebt = activeCreditCards.Sum(c => c.CurrentDebt);

                    averageDebt = (totalLoanDebt + totalCreditCardDebt) / activeClients.Count;
                }

                return new AdminDashboardViewModel
                {
                    TotalHistoricalTransactions = allTransactions.Count,
                    TodayTransactions = allTransactions.Count(t => t.TransactionDate.Date == today),
                    TotalHistoricalPayments = allPayments.Count,
                    TodayPayments = allPayments.Count(t => t.TransactionDate.Date == today),
                    ActiveClientsCount = activeClients?.Count ?? 0,
                    InactiveClientsCount = inactiveClients?.Count ?? 0,
                    ActiveSavingsAccountsCount = activeSavings.Count,
                    ActiveLoansCount = activeLoans.Count,
                    ActiveCreditCardsCount = activeCreditCards.Count,
                    TotalFinancialProducts = activeSavings.Count + activeLoans.Count + activeCreditCards.Count,
                    AverageClientDebt = averageDebt
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al generar el Dashboard del Administrador.");
                throw;
            }
        }

        public async Task<CashierDashboardViewModel> GetCashierDashboardAsync(string cashierId)
        {
            try
            {
                var today = DateTime.Today;
                Guid.TryParse(cashierId, out Guid cashierGuid);

                var allTransactions = await _transactionRepo.GetAllAsync();

                var cashierTodayTransactions = allTransactions
                    .Where(t => t.TransactionDate.Date == today &&
                                t.CashierId == cashierGuid &&
                                t.Status == "APROBADA")
                    .ToList();

                int deposits = cashierTodayTransactions.Count(t => t.Origin == "DEPÓSITO");
                int withdrawals = cashierTodayTransactions.Count(t => t.Beneficiary == "RETIRO");
                int payments = cashierTodayTransactions.Count(t =>
                    t.TransactionType == "DÉBITO" &&
                    t.Beneficiary != "RETIRO" &&
                    t.Origin != "DEPÓSITO");

                return new CashierDashboardViewModel
                {
                    TodayTransactions = cashierTodayTransactions.Count,
                    TodayDeposits = deposits,
                    TodayWithdrawals = withdrawals,
                    TodayPayments = payments
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al generar el Dashboard del Cajero para el usuario {CashierId}.", cashierId);
                throw;
            }
        }
    }
}