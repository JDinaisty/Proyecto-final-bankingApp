using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.CreditCard
{
    public record ConsumptionReadDto(
        Guid Id,
        DateTime Date,
        decimal Amount,
        string CommerceName,
        string Status
    ) : ReadDto(Id)
    {
        // Constructor de 0 argumentos exigido por AutoMapper
        public ConsumptionReadDto() : this(Guid.Empty, DateTime.MinValue, 0, string.Empty, string.Empty)
        {
        }
    }
}
