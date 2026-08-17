namespace ArtemisBankLogic.ViewModels.LoanVM
{
    public class LoanViewModel
    {
        public Guid Id { get; set; }
        public Guid ClientId { get; set; } // agregue esta linea para poder poder cruzar los datos en el controlador  para que el ViewModel sepa quién es el cliente
        public string LoanNumber { get; set; } = string.Empty;
        public string ClientFullName { get; set; } = string.Empty;
        public decimal CapitalAmount { get; set; }
        public int TotalInstallments { get; set; }
        public int PaidInstallments { get; set; }
        public decimal PendingAmount { get; set; }
        public decimal AnnualInterestRate { get; set; }
        public int TermInMonths { get; set; }
        public string Status { get; set; } = string.Empty;
        public string ClientPaymentStatus { get; set; } = string.Empty;
    }
}
