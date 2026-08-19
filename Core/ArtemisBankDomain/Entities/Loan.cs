using System;
using System.Collections.Generic;

namespace Core.Domain.Entities
{
    public class Loan : BaseEntity
    {
        public string LoanNumber { get; set; }
        public decimal CapitalAmount { get; set; }
        public int TermInMonths { get; set; }
        public decimal AnnualInterestRate { get; set; }
        public decimal PendingAmount { get; set; }
        public string Status { get; set; }

        public Guid ClientId { get; set; }
        // Se agrega este campo exigido por la regla de negocio
        public string AdminUserId { get; set; } = string.Empty;
        public virtual ICollection<AmortizationQuota> AmortizationQuotas { get; set; } = new List<AmortizationQuota>();
    }
}