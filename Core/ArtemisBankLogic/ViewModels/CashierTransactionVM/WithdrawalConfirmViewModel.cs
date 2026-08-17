namespace ArtemisBankLogic.ViewModels.CashierTransactionVM
{
    public class WithdrawalConfirmViewModel
    {
        public Guid AccountId { get; set; }
        public string AccountNumber { get; set; } = string.Empty;
        public string OwnerName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string ClientEmail { get; set; } = string.Empty;
    }
}