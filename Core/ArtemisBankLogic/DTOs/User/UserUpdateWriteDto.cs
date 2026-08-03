using ArtemisBankLogic.DTOs.General;

namespace Application.DTOs.User
{
    /// <summary>
    /// DTO específico para actualizar perfiles, donde la contraseña y el rol pueden no requerir actualización.
    /// </summary>
    public class UserUpdateWriteDto : WriteDto
    {
        public required string FirstName { get; set; }
        public required string LastName { get; set; }
        public required string Identification { get; set; }
        public required string Email { get; set; }
        public required string UserName { get; set; }

        // Opcionales durante actualización
        public string? Password { get; set; }
        public string? ConfirmPassword { get; set; }

        public decimal? AdditionalAmount { get; set; } // Solo para clientes y comercios
    }
}