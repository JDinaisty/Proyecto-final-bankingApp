using System.ComponentModel.DataAnnotations;

namespace ArtemisBankLogic.ViewModels.CashierTransactionVM
{
    public class CashierLoanPaymentViewModel
    {
        [Required(ErrorMessage = "El número de cuenta origen es requerido.")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "El número de cuenta ingresado no corresponde a una cuenta válida.")]
        [Display(Name = "Número de cuenta origen")]
        public string SourceAccountNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "El número del préstamo es requerido.")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "El número de préstamo ingresado no corresponde a un préstamo válido.")]
        [Display(Name = "Número del préstamo")]
        public string LoanNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "El monto a pagar es requerido.")]
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "El monto a pagar debe ser mayor que cero.")]
        [Display(Name = "Monto a pagar")]
        public decimal Amount { get; set; }
    }
}
