using System.ComponentModel.DataAnnotations;

namespace ArtemisBankLogic.ViewModels.CashierTransactionVM
{
    public class CashierThirdPartyTransferViewModel
    {
        [Required(ErrorMessage = "El número de cuenta origen es requerido.")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "El número de cuenta origen ingresado no corresponde a una cuenta válida.")]
        [Display(Name = "Número de cuenta origen")]
        public string SourceAccountNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "El número de cuenta destino es requerido.")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "El número de cuenta destino ingresado no corresponde a una cuenta válida.")]
        [Display(Name = "Número de cuenta destino")]
        public string DestinationAccountNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "El monto de la transacción es requerido.")]
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "El monto de la transacción debe ser mayor que cero.")]
        [Display(Name = "Monto de la transacción")]
        public decimal Amount { get; set; }
    }
}
