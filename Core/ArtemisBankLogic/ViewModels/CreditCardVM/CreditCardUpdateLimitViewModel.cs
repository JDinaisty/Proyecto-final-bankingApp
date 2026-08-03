using System.ComponentModel.DataAnnotations;

namespace ArtemisBankLogic.ViewModels.CreditCardVM
{
    public class CreditCardUpdateLimitViewModel
    {
        public Guid Id { get; set; }

        [Required(ErrorMessage = "El límite de la tarjeta es requerido.")]
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "El límite de la tarjeta debe ser mayor que cero.")]
        [Display(Name = "Límite de la tarjeta")]
        public decimal CreditLimit { get; set; }
    }
}
