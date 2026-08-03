using System.ComponentModel.DataAnnotations;


namespace ArtemisBankLogic.ViewModels.CashierTransactionVM
{
    public class CashierCreditCardPaymentViewModel
    {
        [Required(ErrorMessage = "El número de cuenta origen es requerido.")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "El número de cuenta ingresado no corresponde a una cuenta válida.")]
        [Display(Name = "Número de cuenta origen")]
        public string SourceAccountNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "El número de tarjeta de crédito es requerido.")]
        [StringLength(16, MinimumLength = 16, ErrorMessage = "El número de tarjeta ingresado no corresponde a una tarjeta válida.")]
        [Display(Name = "Número de tarjeta de crédito")]
        public string CreditCardNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "El monto a pagar es requerido.")]
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "El monto a pagar debe ser mayor que cero.")]
        [Display(Name = "Monto a pagar")]
        public decimal Amount { get; set; }
    }
}
