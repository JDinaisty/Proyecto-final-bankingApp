using ArtemisBankLogic.DTOs.General;

namespace Application.DTOs.User
{
    /// <summary>
    /// DTO para la creación de usuarios vía API o panel administrativo,
    /// agnóstico a las validaciones web.
    /// </summary>
    public class UserWriteDto : WriteDto
    {
        public required string FirstName { get; set; }
        public required string LastName { get; set; }
        public required string Identification { get; set; }
        public required string Email { get; set; }
        public required string UserName { get; set; }
        public required string Password { get; set; }
        public required string ConfirmPassword { get; set; }
        public required string Role { get; set; } // Administrador, Cajero, Cliente
        public decimal? InitialAmount { get; set; } // Solo para clientes
    }
}