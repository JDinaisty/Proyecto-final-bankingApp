using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.Transaction
{
    public record TransactionReadDto(
        Guid Id,
        DateTime Date, // Mapeado de TransactionDate
        decimal Amount,
        string TransactionType, // CRÉDITO o DÉBITO
        string Origin,
        string Beneficiary,
        string Status
    ) : ReadDto(Id);
}
