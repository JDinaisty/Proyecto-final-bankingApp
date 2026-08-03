namespace Core.Domain.Entities
{
    public class Consumption : BaseEntity
    {
        public DateTime Date { get; set; } = DateTime.UtcNow;
        public decimal Amount { get; set; }
        public string CommerceName { get; set; }
        public string Status { get; set; }

        public Guid CreditCardId { get; set; }

        public virtual CreditCard CreditCard { get; set; }
    }
}