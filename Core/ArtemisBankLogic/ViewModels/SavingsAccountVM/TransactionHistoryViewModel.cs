namespace ArtemisBankLogic.ViewModels.SavingsAccountVM
{
    public class TransactionHistoryViewModel
    {
        public Guid Id { get; set; }
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string TransactionType { get; set; } = string.Empty;
        public string Beneficiary { get; set; } = string.Empty;
        public string Origin { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }
}
