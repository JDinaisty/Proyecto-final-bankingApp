namespace ArtemisBankLogic.ViewModels.LoanVM
{
    public class CashierLoanPaymentConfirmViewModel
    {
        public Guid SourceAccountId { get; set; }
        public Guid LoanId { get; set; }
        public string SourceOwnerName { get; set; } = string.Empty;
        public string SourceAccountNumber { get; set; } = string.Empty;
        public string LoanOwnerName { get; set; } = string.Empty;
        public string LoanNumber { get; set; } = string.Empty;
        public decimal EnteredAmount { get; set; }
        public decimal EffectiveAmount { get; set; }
        public string SourceOwnerEmail { get; set; } = string.Empty;
        public string LoanOwnerEmail { get; set; } = string.Empty;
    }
}
