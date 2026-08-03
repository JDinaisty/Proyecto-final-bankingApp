using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.Loan
{
    public record AmortizationQuotaReadDto(
        Guid Id,
        int InstallmentNumber,
        DateTime DueDate,
        decimal InstallmentAmount,
        decimal InterestAmount,
        decimal CapitalAmount,
        decimal PendingInstallmentAmount,
        string PaymentStatus,
        bool IsLate
    ) : ReadDto(Id);
}
