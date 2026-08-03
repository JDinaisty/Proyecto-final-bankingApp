namespace Application.DTOs.User
{
    public class ResetPasswordRequestDto
    {
        public required string UserId { get; set; }
        public required string token { get; set; }
        public required string NewPassword { get; set; }

    }
}
