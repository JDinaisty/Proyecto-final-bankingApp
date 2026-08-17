using Application.Interfaces.Generics;
using ArtemisBankLogic.ViewModels.DashboardVM;
using Core.Application.Interfaces.Identity;
using Core.Application.Interfaces.Services;
using Core.Domain.Entities;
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

        public DashboardService(
            IGenericReadRepository<Transaction> transactionRepo,
            IUserQueriesService userQueriesService,
            IGenericReadRepository<SavingsAccount> savingsAccountRepo,
            IGenericReadRepository<Loan> loanRepo,
            IGenericReadRepository<CreditCard> creditCardRepo)
        {
            _transactionRepo = transactionRepo;
            _userQueriesService = userQueriesService;
            _savingsAccountRepo = savingsAccountRepo;
            _loanRepo = loanRepo;
            _creditCardRepo = creditCardRepo;
        }

        public async Task<AdminDashboardViewModel> GetAdminDashboardAsync()
        {
            var today = DateTime.Today;

            // 1. Traemos todas las transacciones de la base de datos
            var allTransactions = await _transactionRepo.GetAllAsync();

            // 2. FILTRO DE PAGOS CORREGIDO
            var allPayments = allTransactions
                .Where(t => t.Status == "APROBADA" &&
                            t.TransactionType == "DÉBITO" &&
                            t.Beneficiary != "RETIRO")
                .ToList();

            // 3. Traemos clientes activos e inactivos mediante el servicio que ya tienes
            var activeClientsR = await _userQueriesService.GetUsersByRoleAsync("Cliente", true);
            var inactiveClientsR = await _userQueriesService.GetUsersByRoleAsync("Cliente", false);

            var activeClients = activeClientsR.Data;
            var inactiveClients = inactiveClientsR.Data;

            // 4. Traemos los productos financieros y los filtramos por su estado activo
            var savingsAccounts = await _savingsAccountRepo.GetAllAsync();
            var activeSavings = savingsAccounts.Where(s => s.Status == "Activa").ToList();

            var loans = await _loanRepo.GetAllAsync();
            var activeLoans = loans.Where(l => l.Status == "Activo").ToList();

            var creditCards = await _creditCardRepo.GetAllAsync();
            var activeCreditCards = creditCards.Where(c => c.Status == "Activa").ToList();

            // 5. Calculamos el promedio de deuda por cliente (Préstamos + Tarjetas)
            decimal averageDebt = 0;
            if (activeClients != null && activeClients.Count > 0)
            {
                decimal totalLoanDebt = activeLoans.Sum(l => l.PendingAmount);
                decimal totalCreditCardDebt = activeCreditCards.Sum(c => c.CurrentDebt);

                averageDebt = (totalLoanDebt + totalCreditCardDebt) / activeClients.Count;
            }

            // 6. Retornamos el ViewModel mapeado a la vista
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
        public async Task<CashierDashboardViewModel> GetCashierDashboardAsync(string cashierId)
        {
            var today = DateTime.Today;

            // Convertimos el string a Guid para que coincida con tu entidad Transaction
            Guid.TryParse(cashierId, out Guid cashierGuid);

            // Traemos todas las transacciones
            var allTransactions = await _transactionRepo.GetAllAsync();

            // 1. REGLA DE NEGOCIO: Filtramos usando t.CashierId
            var cashierTodayTransactions = allTransactions
                .Where(t => t.TransactionDate.Date == today &&
                            t.CashierId == cashierGuid &&
                            t.Status == "APROBADA")
                .ToList();

            // 2. Filtro de Depósitos: El origen debe ser "DEPÓSITO"
            int deposits = cashierTodayTransactions.Count(t => t.Origin == "DEPÓSITO");

            // 3. Filtro de Retiros: El beneficiario debe ser "RETIRO"
            int withdrawals = cashierTodayTransactions.Count(t => t.Beneficiary == "RETIRO");

            // 4. Filtro de Pagos (Tarjetas y Préstamos)
            int payments = cashierTodayTransactions.Count(t =>
                t.TransactionType == "DÉBITO" &&
                t.Beneficiary != "RETIRO" &&
                t.Origin != "DEPÓSITO");

            // 5. Mapeo final al ViewModel
            return new CashierDashboardViewModel
            {
                TodayTransactions = cashierTodayTransactions.Count,
                TodayDeposits = deposits,
                TodayWithdrawals = withdrawals,
                TodayPayments = payments
            };
        }
    }
}