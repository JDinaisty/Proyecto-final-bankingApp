using ArtemisBankLogic.DTOs.General;

namespace Core.Application.DTOs.User
{
    public record UserReadDto(
            Guid id, // <-- Debe ir en minúscula para evitar la colisión de JSON
            string FirstName,
            string LastName,
            string Identification,
            string Email,
            string UserName,
            string Role,
            bool IsActive,
            DateTime CreatedAt
        ) : ReadDto(id)
    {
        // Constructor de 0 argumentos requerido por AutoMapper
        public UserReadDto() : this(
            Guid.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            false,
            DateTime.MinValue)
        {
        }
    }
}
