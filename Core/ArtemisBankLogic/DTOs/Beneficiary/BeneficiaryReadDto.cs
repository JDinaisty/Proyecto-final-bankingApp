using ArtemisBankLogic.DTOs.General;

namespace Core.Application.DTOs.Beneficiaries
{

    public record BeneficiaryReadDto(
        Guid Id,
        string AccountNumber,
        string FirstName,
        string LastName
    ) : ReadDto(Id);
}