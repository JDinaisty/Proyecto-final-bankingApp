using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.CreditCard
{
    public record CreditCardReadDto(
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
        DateTime CreatedAt
    ) : ReadDto(id)
    {
        // Constructor de 0 argumentos exigido por AutoMapper
        public CreditCardReadDto() : this(Guid.Empty, string.Empty, string.Empty, Guid.Empty, string.Empty, 0, 0, 0, string.Empty, string.Empty, DateTime.MinValue)
        {
        }
    }
}
