using System;

namespace Core.Domain.Entities
{
    public class Transaction : BaseEntity
    {
        public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
        public decimal Amount { get; set; }
        public string TransactionType { get; set; }
        public string Origin { get; set; }
        public string Beneficiary { get; set; }
        public string Status { get; set; }

        public Guid? CashierId { get; set; }
        public Guid SavingsAccountId { get; set; }
        public virtual SavingsAccount SavingsAccount { get; set; }
    }
}