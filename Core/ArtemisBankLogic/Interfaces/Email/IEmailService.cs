using Application.DTOs;

namespace Application.Interfaces.Services
{
    public interface IEmailService
    {
        Task SendAsync(EmailRequestDto emailRequestDto);
        string HtmlBodyCreateDefault(string userName, string confirmationLink);
        string HtmlBodyResetDefault(string userName, string resetLink);
    }
}