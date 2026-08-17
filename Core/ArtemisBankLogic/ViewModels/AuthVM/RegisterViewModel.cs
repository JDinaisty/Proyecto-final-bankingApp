using System.ComponentModel.DataAnnotations;

namespace ArtemisBankLogic.ViewModels.AuthVM
{
    /// <summary>
    /// ViewModel compartido para el registro.
    /// </summary>
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Debe completar todos los campos requeridos (Nombre).")]
        [Display(Name = "Nombre")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Debe completar todos los campos requeridos (Apellido).")]
        [Display(Name = "Apellido")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Debe completar todos los campos requeridos (Teléfono).")]
        [Phone(ErrorMessage = "Formato de teléfono inválido.")]
        [Display(Name = "Teléfono")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Debe completar todos los campos requeridos (Nombre de usuario).")]
        [Display(Name = "Nombre de usuario")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Debe completar todos los campos requeridos (Correo electrónico).")]
        [EmailAddress(ErrorMessage = "Debe ingresar un correo electrónico válido.")]
        [Display(Name = "Correo electrónico")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Debe completar todos los campos requeridos (Contraseña).")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Debe completar todos los campos requeridos (Confirmar contraseña).")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "La contraseña y la confirmación de contraseña no coinciden.")]
        [Display(Name = "Confirmar contraseña")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Debe completar todos los campos requeridos (Tipo de usuario).")]
        [Display(Name = "Tipo de usuario")]
        public string UserType { get; set; } = string.Empty; // "Cliente" o "Agente"

    }
}