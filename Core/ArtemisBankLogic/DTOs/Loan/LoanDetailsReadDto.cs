using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.Loan
{
    public record LoanDetailsReadDto(
        Guid Id,
        string LoanNumber,
        Guid ClientId,
        string ClientFullName,
        decimal CapitalAmount,
        decimal AnnualInterestRate,
        int TermInMonths,
        decimal MonthlyInstallment,
        decimal PendingAmount,
        string Status,
        string ClientPaymentStatus,
        DateTime CreatedAt,
        IEnumerable<AmortizationQuotaReadDto> Amortization
    ) : ReadDto(Id);
}
