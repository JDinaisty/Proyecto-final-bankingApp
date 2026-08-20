using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.CreditCard
{
    public record CreditCardDetailsReadDto(
        Guid id,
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
    ) : ReadDto(id)
    {
        // Constructor de 0 argumentos exigido por AutoMapper
        public CreditCardDetailsReadDto() : this(Guid.Empty, string.Empty, string.Empty, Guid.Empty, string.Empty, 0, 0, 0, string.Empty, string.Empty, DateTime.MinValue, Enumerable.Empty<ConsumptionReadDto>())
        {
        }
    }
}
