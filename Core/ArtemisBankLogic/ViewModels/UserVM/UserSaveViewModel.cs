using System.ComponentModel.DataAnnotations;

namespace ArtemisBankLogic.ViewModels.UserVM
{
    public class UserSaveViewModel
    {
        public Guid? Id { get; set; } // Null for Create, Valued for Edit

        [Required(ErrorMessage = "El nombre es requerido.")]
        [Display(Name = "Nombre")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "El apellido es requerido.")]
        [Display(Name = "Apellido")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "La cédula es requerida.")]
        [Display(Name = "Cédula")]
        public string Identification { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo electrónico es requerido.")]
        [EmailAddress(ErrorMessage = "El correo electrónico debe tener un formato válido.")]
        [Display(Name = "Correo electrónico")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre de usuario es requerido.")]
        [Display(Name = "Nombre de usuario")]
        public string UserName { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string? Password { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Confirmar contraseña")]
        [Compare("Password", ErrorMessage = "La contraseña y la confirmación de contraseña deben coincidir.")]
        public string? ConfirmPassword { get; set; }

        [Required(ErrorMessage = "El tipo de usuario es requerido.")]
        [Display(Name = "Tipo de usuario")]
        public string Role { get; set; } = string.Empty;

        [Display(Name = "Monto inicial")]
        [Range(0, (double)decimal.MaxValue, ErrorMessage = "El monto inicial no puede ser negativo.")]
        public decimal? InitialAmount { get; set; }

        [Display(Name = "Monto adicional")]
        [Range(0, (double)decimal.MaxValue, ErrorMessage = "El monto adicional no puede ser negativo.")]
        public decimal? AdditionalAmount { get; set; }
    }
}
