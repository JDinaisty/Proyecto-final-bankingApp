using System;
using System.ComponentModel.DataAnnotations;

namespace ArtemisBankLogic.ViewModels.ClientTransactionVM
{
    public class TransferViewModel
    {
        [Required(ErrorMessage = "La cuenta de origen es requerida.")]
        [Display(Name = "Cuenta de origen")]
        public Guid SourceAccountId { get; set; }

        [Required(ErrorMessage = "La cuenta de destino es requerida.")]
        [Display(Name = "Cuenta de destino")]
        public Guid DestinationAccountId { get; set; }

        [Required(ErrorMessage = "El monto a transferir es requerido.")]
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "El monto a transferir debe ser mayor que cero.")]
        [Display(Name = "Monto a transferir")]
        public decimal Amount { get; set; }
    }
}