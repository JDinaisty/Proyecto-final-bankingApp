using System.ComponentModel.DataAnnotations;

namespace ArtemisBankLogic.ViewModels.ClientTransactionVM
{
    public class CashAdvanceViewModel
    {
        [Required(ErrorMessage = "La tarjeta de crédito origen es requerida.")]
        [Display(Name = "Tarjeta de crédito origen")]
        public Guid SourceCreditCardId { get; set; }

        [Required(ErrorMessage = "La cuenta de ahorro destino es requerida.")]
        [Display(Name = "Cuenta de ahorro destino")]
        public Guid DestinationAccountId { get; set; }

        [Required(ErrorMessage = "El monto del avance de efectivo es requerido.")]
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "El monto del avance debe ser mayor que cero.")]
        [Display(Name = "Monto del avance de efectivo")]
        public decimal Amount { get; set; }
    }
}
