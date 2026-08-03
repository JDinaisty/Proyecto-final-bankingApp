using System.ComponentModel.DataAnnotations;

namespace ArtemisBankLogic.ViewModels.CashierTransactionVM
{
    public class WithdrawalViewModel
    {
        [Required(ErrorMessage = "El número de cuenta origen es requerido.")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "El número de cuenta ingresado no corresponde a una cuenta válida.")]
        [Display(Name = "Número de cuenta origen")]
        public string SourceAccountNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "El monto a retirar es requerido.")]
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "El monto a retirar debe ser mayor que cero.")]
        [Display(Name = "Monto a retirar")]
        public decimal Amount { get; set; }
    }
}
