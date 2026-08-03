using System.ComponentModel.DataAnnotations;

namespace ArtemisBankLogic.ViewModels.CashierTransactionVM
{
    public class DepositViewModel
    {
        [Required(ErrorMessage = "El número de cuenta destino es requerido.")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "El número de cuenta ingresado no corresponde a una cuenta válida.")]
        [Display(Name = "Número de cuenta destino")]
        public string DestinationAccountNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "El monto a depositar es requerido.")]
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "El monto a depositar debe ser mayor que cero.")]
        [Display(Name = "Monto a depositar")]
        public decimal Amount { get; set; }
    }
}
