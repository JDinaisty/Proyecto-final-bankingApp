using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.Commerce
{
    public class CommerceWriteDto : WriteDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string RNC { get; set; } = string.Empty;
    }
}
