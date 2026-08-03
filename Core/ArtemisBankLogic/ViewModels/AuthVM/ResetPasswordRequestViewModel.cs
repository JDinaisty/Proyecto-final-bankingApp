using System.ComponentModel.DataAnnotations;

namespace ArtemisBankLogic.ViewModels.AuthVM
{
    public class ResetPasswordRequestViewModel
    {
        [Required(ErrorMessage = "El nombre de usuario es requerido.")]
        [Display(Name = "Nombre de usuario")]
        public string UserName { get; set; } = string.Empty;
    }
}
