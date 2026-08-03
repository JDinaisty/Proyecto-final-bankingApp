namespace ArtemisBankLogic.DTOs.Commerce
{
    public record CommerceAssociatedUserDto(
        Guid Id,
        string UserName,
        string Email,
        bool IsActive
    );
}
