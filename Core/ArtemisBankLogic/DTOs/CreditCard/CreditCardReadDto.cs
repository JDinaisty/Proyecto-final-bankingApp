using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.CreditCard
{
    public record CreditCardReadDto(
        Guid Id,
        string MaskedCardNumber,
        string LastFourDigits,
        Guid ClientId,
        string ClientFullName,
        decimal CreditLimit,
        decimal AvailableCredit,
        decimal CurrentDebt,
        string ExpirationDate,
        string Status,
        DateTime CreatedAt
    ) : ReadDto(Id);
}
