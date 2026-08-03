namespace ArtemisBankLogic.ViewModels.CreditCardVM
{
    public class ConsumptionViewModel
    {
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string CommerceName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }
}
