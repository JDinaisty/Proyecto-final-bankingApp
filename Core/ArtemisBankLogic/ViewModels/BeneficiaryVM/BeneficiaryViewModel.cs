namespace ArtemisBankLogic.ViewModels.BeneficiaryVM
{
    public class BeneficiaryViewModel
    {
        public Guid Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string AccountNumber { get; set; } = string.Empty;
    }
}
