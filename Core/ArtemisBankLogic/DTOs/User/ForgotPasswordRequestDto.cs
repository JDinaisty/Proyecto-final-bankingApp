namespace Application.DTOs.User
{
    public class ForgotPasswordRequestDto
    {
        public required string UserName { get; set; }
        public required string origin { get; set; }
    }
}
