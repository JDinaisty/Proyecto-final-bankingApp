using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.CreditCard
{
    public record ConsumptionReadDto(
        Guid Id,
        DateTime Date,
        decimal Amount,
        string CommerceName,
        string Status
    ) : ReadDto(Id);
}
