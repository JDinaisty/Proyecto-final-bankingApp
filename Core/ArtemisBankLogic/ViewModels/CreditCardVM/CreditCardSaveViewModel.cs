using System.ComponentModel.DataAnnotations;

namespace ArtemisBankLogic.ViewModels.CreditCardVM
{
    public class CreditCardSaveViewModel
    {
        [Required(ErrorMessage = "Debe seleccionar un cliente para continuar.")]
        public Guid ClientId { get; set; }

        [Required(ErrorMessage = "El límite de crédito es requerido.")]
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "El límite de crédito debe ser mayor que cero.")]
        [Display(Name = "Límite de crédito")]
        public decimal CreditLimit { get; set; }
    }
}
