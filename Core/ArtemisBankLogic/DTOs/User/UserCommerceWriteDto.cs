using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.User
{
    public class UserCommerceWriteDto : WriteDto
    {
        public required string FirstName { get; set; }
        public required string LastName { get; set; }
        public required string Identification { get; set; }
        public required string Email { get; set; }
        public required string UserName { get; set; }
        public required string Password { get; set; }
        public required string ConfirmPassword { get; set; }
        public decimal InitialAmount { get; set; }
    }
}
