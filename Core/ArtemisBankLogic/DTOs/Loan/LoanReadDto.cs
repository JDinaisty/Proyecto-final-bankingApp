using ArtemisBankLogic.DTOs.General;

namespace Core.Application.DTOs.Loans
{

    public record LoanReadDto(
        Guid Id,
        string LoanNumber,
        Guid ClientId,
        string ClientFullName,
        decimal CapitalAmount,
        int TermInMonths,
        decimal AnnualInterestRate,
        decimal PendingAmount,
        decimal MonthlyInstallment,
        int TotalInstallments,
        int PaidInstallments,
        string Status,
        string ClientPaymentStatus,
        DateTime CreatedAt
    ) : ReadDto(Id);


}