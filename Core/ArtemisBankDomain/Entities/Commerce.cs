using System;

namespace Core.Domain.Entities
{
    public class Commerce : BaseEntity
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
        public string RNC { get; set; }

        public Guid ApplicationUserId { get; set; }
    }
}