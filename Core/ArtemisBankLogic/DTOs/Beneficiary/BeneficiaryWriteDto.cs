using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.Beneficiary
{
    public class BeneficiaryWriteDto : WriteDto
    {
        public required string AccountNumber { get; set; }
    }
}
