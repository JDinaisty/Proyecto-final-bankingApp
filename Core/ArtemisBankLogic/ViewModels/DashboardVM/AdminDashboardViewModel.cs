namespace ArtemisBankLogic.ViewModels.DashboardVM
{
    public class AdminDashboardViewModel
    {
        public int TotalHistoricalTransactions { get; set; }
        public int TodayTransactions { get; set; }
        public int TotalHistoricalPayments { get; set; }
        public int TodayPayments { get; set; }
        public int ActiveClientsCount { get; set; }
        public int InactiveClientsCount { get; set; }
        public int TotalFinancialProducts { get; set; }
        public int ActiveLoansCount { get; set; }
        public int ActiveCreditCardsCount { get; set; }
        public int ActiveSavingsAccountsCount { get; set; }
        public decimal AverageClientDebt { get; set; }
    }
}
