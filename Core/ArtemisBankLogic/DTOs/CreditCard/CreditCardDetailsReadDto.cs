using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.CreditCard
{
    public record CreditCardDetailsReadDto(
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
        DateTime CreatedAt,
        IEnumerable<ConsumptionReadDto> Consumptions
    ) : ReadDto(Id);
}
