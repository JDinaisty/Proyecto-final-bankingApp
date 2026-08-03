using ArtemisBankLogic.DTOs.General;

namespace Core.Application.DTOs.SavingsAccounts
{
    public class SavingsAccountWriteDto : WriteDto
    {
        public required Guid ClientId { get; set; }
        public required decimal InitialBalance { get; set; }
    }
}