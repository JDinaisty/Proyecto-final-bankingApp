using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.Commerce
{
    public record CommerceDetailsReadDto(
        Guid Id,
        string Name,
        string Description,
        string Email,
        string PhoneNumber,
        string RNC,
        bool IsActive,
        DateTime CreatedAt,
        CommerceAssociatedUserDto? AssociatedUser
    ) : ReadDto(Id);
}
