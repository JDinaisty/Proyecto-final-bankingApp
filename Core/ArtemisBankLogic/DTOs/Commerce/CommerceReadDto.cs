using Core.Application.DTOs.User;

namespace ArtemisBankLogic.DTOs.Commerce
{
    public class CommerceDto
    {
        public string Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Rnc { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool HasAssociatedUser { get; set; }
        public DateTime CreatedAt { get; set; }
        public UserReadDto? AssociatedUser { get; set; }
    }
}
