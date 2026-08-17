namespace ArtemisBankLogic.ViewModels.CreditCardVM
{
    public class CreditCardViewModel
    {
        public Guid Id { get; set; }
        public string MaskedCardNumber { get; set; } = string.Empty;
        public string LastFourDigits { get; set; } = string.Empty;
        public string ClientId { get; set; } = string.Empty;
        public string ClientFullName { get; set; } = string.Empty;
        public decimal CreditLimit { get; set; }
        public decimal AvailableCredit { get; set; }
        public string ExpirationDate { get; set; } = string.Empty;
        public decimal CurrentDebt { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
