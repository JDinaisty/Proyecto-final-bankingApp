namespace ArtemisBankLogic.ViewModels.SavingsAccountVM
{
    public class SavingsAccountViewModel
    {
        public Guid Id { get; set; }
        public string AccountNumber { get; set; } = string.Empty;
        public Guid ClientId { get; set; }
        public string ClientFullName { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }
}
