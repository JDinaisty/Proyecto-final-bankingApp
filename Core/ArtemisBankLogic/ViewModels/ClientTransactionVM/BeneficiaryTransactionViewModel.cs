using System.ComponentModel.DataAnnotations;

namespace ArtemisBankLogic.ViewModels.ClientTransactionVM
{
    public class BeneficiaryTransactionViewModel
    {
        [Required(ErrorMessage = "El beneficiario es requerido.")]
        [Display(Name = "Beneficiario")]
        public Guid BeneficiaryId { get; set; }

        [Required(ErrorMessage = "La cuenta de origen es requerida.")]
        [Display(Name = "Cuenta de origen")]
        public Guid SourceAccountId { get; set; }

        [Required(ErrorMessage = "El monto a transferir es requerido.")]
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "El monto a transferir debe ser mayor que cero.")]
        [Display(Name = "Monto a transferir")]
        public decimal Amount { get; set; }
    }
}
