namespace Application.DTOs.User
{
    public class ChangePasswordDto
    {
        public required string UserName { get; set; }
        public string OldPassword { get; set; }
        public string NewPassword { get; set; }
    }
}
