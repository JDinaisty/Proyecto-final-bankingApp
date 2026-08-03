using System;
using System.Collections.Generic;

namespace Core.Domain.Entities
{
    public class CreditCard : BaseEntity
    {
        public string CardNumber { get; set; }
        public decimal CreditLimit { get; set; }
        public decimal CurrentDebt { get; set; } = 0m;
        public string ExpirationDate { get; set; }
        public string CVCHash { get; set; }
        public string Status { get; set; }

        public Guid ClientId { get; set; }
        public virtual ICollection<Consumption> Consumptions { get; set; } = new List<Consumption>();
    }
}