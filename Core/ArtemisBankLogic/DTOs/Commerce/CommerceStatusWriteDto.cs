using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.Commerce
{
    public class CommerceStatusWriteDto : WriteDto
    {
        public required bool Status { get; set; }
    }
}
