using System;
using System.Collections.Generic;
using System.Transactions;

namespace Core.Domain.Entities
{
    public class SavingsAccount : BaseEntity
    {
        public string AccountNumber { get; set; }
        public decimal Balance { get; set; } = 0m;
        public string Type { get; set; }
        public string Status { get; set; }

        public Guid ClientId { get; set; }

        public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    }
}