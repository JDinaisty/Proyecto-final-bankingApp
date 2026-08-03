using System.ComponentModel.DataAnnotations;

namespace ArtemisBankLogic.ViewModels.ClientTransactionVM
{
    public class LoanPaymentViewModel
    {
        [Required(ErrorMessage = "El préstamo a pagar es requerido.")]
        [Display(Name = "Préstamo a pagar")]
        public Guid DestinationLoanId { get; set; }

        [Required(ErrorMessage = "La cuenta de origen es requerida.")]
        [Display(Name = "Cuenta de origen")]
        public Guid SourceAccountId { get; set; }

        [Required(ErrorMessage = "El monto a pagar es requerido.")]
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "El monto a pagar debe ser mayor que cero.")]
        [Display(Name = "Monto a pagar")]
        public decimal Amount { get; set; }
    }
}
