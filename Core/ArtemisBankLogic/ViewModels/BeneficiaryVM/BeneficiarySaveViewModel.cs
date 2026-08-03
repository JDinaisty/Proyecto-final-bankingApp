using System.ComponentModel.DataAnnotations;

namespace ArtemisBankLogic.ViewModels.BeneficiaryVM
{
    public class BeneficiarySaveViewModel
    {
        [Required(ErrorMessage = "El número de cuenta es requerido.")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "El número de cuenta debe contener exactamente 9 dígitos.")]
        [Display(Name = "Número de cuenta")]
        public string AccountNumber { get; set; } = string.Empty;
    }
}
