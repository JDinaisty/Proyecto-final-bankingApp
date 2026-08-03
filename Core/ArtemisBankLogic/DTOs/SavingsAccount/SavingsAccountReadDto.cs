using ArtemisBankLogic.DTOs.General;

namespace Core.Application.DTOs.SavingsAccounts
{

    public record SavingsAccountReadDto(
        Guid Id,
        string AccountNumber,
        Guid ClientId,
        string ClientFullName,
        string Identification,
        decimal Balance,
        string Type,
        string Status,
        DateTime CreatedAt
    ) : ReadDto(Id);
}