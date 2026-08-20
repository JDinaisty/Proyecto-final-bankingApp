using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.Loan
{
    public record LoanDetailsReadDto(
        Guid id,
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
    ) : ReadDto(id)
    {
        // Constructor de 0 argumentos exigido obligatoriamente por AutoMapper
        public LoanDetailsReadDto() : this(
            Guid.Empty,
            string.Empty,
            Guid.Empty,
            string.Empty,
            0,
            0,
            0,
            0,
            0,
            string.Empty,
            string.Empty,
            DateTime.MinValue,
            Enumerable.Empty<AmortizationQuotaReadDto>()
        )
        {
        }
    }
}
