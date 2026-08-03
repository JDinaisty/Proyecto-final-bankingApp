using System;

namespace Core.Domain.Entities
{
    public class AmortizationQuota : BaseEntity
    {
        public int InstallmentNumber { get; set; }
        public DateTime DueDate { get; set; }
        public decimal InstallmentAmount { get; set; }
        public decimal InterestAmount { get; set; }
        public decimal CapitalAmount { get; set; }
        public decimal PendingInstallmentAmount { get; set; }
        public string PaymentStatus { get; set; }
        public bool IsLate { get; set; } = false;

        public Guid LoanId { get; set; }

        public virtual Loan Loan { get; set; }
    }
}