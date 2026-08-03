using Microsoft.AspNetCore.Identity;

namespace Identity.Entities
{
    /// <summary>
    /// Usuario de la aplicación extendiendo IdentityUser para ASP.NET Core Identity.
    /// Al estar en un contexto separado (IdentityContext), no posee propiedades de navegación
    /// directas hacia las entidades del dominio de persistencia.
    /// </summary>
    public class ApplicationUser : IdentityUser
    {
        public required string FirstName { get; set; }
        public required string LastName { get; set; }

        // Cédula o identificador de comercio
        public required string Identification { get; set; }

        // Define si la cuenta fue activada vía correo o inhabilitada por el administrador
        public bool IsActiveAccount { get; set; } = false;

        // Almacenado por conveniencia (Administrador, Cliente, Cajero, Comercio)
        public required string Role { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}