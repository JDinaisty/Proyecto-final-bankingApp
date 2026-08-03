using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.Commerce
{
    public record CommerceReadDto(
        Guid Id,
        string Name,
        string Description,
        string Email,
        string PhoneNumber,
        string RNC,
        bool IsActive,
        bool HasAssociatedUser,
        DateTime CreatedAt
    ) : ReadDto(Id);
}
