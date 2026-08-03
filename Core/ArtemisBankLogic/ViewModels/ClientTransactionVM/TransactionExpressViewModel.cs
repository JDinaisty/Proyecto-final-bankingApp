using System.ComponentModel.DataAnnotations;

namespace ArtemisBankLogic.ViewModels.ClientTransactionVM
{
    public class TransactionExpressViewModel
    {
        [Required(ErrorMessage = "El número de cuenta destino es requerido.")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "El número de cuenta destino debe contener exactamente 9 dígitos.")]
        [Display(Name = "Número de cuenta destino")]
        public string DestinationAccountNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "El monto a transferir es requerido.")]
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "El monto a transferir debe ser mayor que cero.")]
        [Display(Name = "Monto a transferir")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "La cuenta de origen es requerida.")]
        [Display(Name = "Cuenta de origen")]
        public Guid SourceAccountId { get; set; }
    }
}
