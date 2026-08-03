using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.Commerce
{
    public class CommerceWriteDto : WriteDto
    {
        public required string Name { get; set; }
        public string? Description { get; set; }
        public required string Email { get; set; }
        public required string PhoneNumber { get; set; }
        public required string RNC { get; set; }
    }
}
