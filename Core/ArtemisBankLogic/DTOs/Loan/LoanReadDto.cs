using ArtemisBankLogic.DTOs.General;
using System;

namespace Core.Application.DTOs.Loans
{
    public record LoanReadDto(
        Guid id,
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
    ) : ReadDto(id)
    {
        public LoanReadDto() : this(
            Guid.Empty,          // Id
            string.Empty,        // LoanNumber
            Guid.Empty,          // ClientId
            string.Empty,        // ClientFullName
            0m,                  // CapitalAmount
            0,                   // TermInMonths
            0m,                  // AnnualInterestRate
            0m,                  // PendingAmount
            0m,                  // MonthlyInstallment
            0,                   // TotalInstallments
            0,                   // PaidInstallments
            string.Empty,        // Status
            string.Empty,        // ClientPaymentStatus
            DateTime.MinValue    // CreatedAt
        )
        {
        }
    }
}
