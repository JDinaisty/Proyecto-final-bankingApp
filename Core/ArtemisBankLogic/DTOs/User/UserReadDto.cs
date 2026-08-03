using ArtemisBankLogic.DTOs.General;

namespace Core.Application.DTOs.User
{
    public record UserReadDto(
        Guid Id,
        string UserName,
        string FirstName,
        string LastName,
        string Identification,
        string Email,
        string Role,
        bool IsActive,
        DateTime CreatedAt
    ) : ReadDto(Id);
}
