namespace Core.Domain.Entities
{
    public class Beneficiary : BaseEntity
    {
        public string AccountNumber { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }

        public Guid ClientId { get; set; }
    }
}