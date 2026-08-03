using Application.DTOs;
using Application.Interfaces.Services;
using Domain.ValueObjects;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;


namespace Shared.ExternalServices
{
    public class EmailService : IEmailService
    {
        public readonly MailSettings _mailSettings;
        public readonly ILogger<EmailService> _logger;

        public EmailService(IOptions<MailSettings> mailSettings, ILogger<EmailService> logger)
        {
            _mailSettings = mailSettings.Value;
            _logger = logger;
        }

        public async Task SendAsync(EmailRequestDto emailRequestDto)
        {
            try
            {
                emailRequestDto.ToRange?.Add(emailRequestDto.To ?? "");

                MimeMessage email = new()
                {
                    Sender = MailboxAddress.Parse(_mailSettings.EmailFrom),
                    Subject = emailRequestDto.Subject,

                };
                foreach (var toItem in emailRequestDto.ToRange ?? [])
                {
                    email.To.Add(MailboxAddress.Parse(toItem));
                }

                BodyBuilder bodyBuilder = new()
                {
                    HtmlBody = emailRequestDto.HtmlBody
                };

                email.Body = bodyBuilder.ToMessageBody();

                using SmtpClient smtpClient = new();
                await smtpClient.ConnectAsync(_mailSettings.SmtpHost, _mailSettings.SmtpPort, MailKit.Security.SecureSocketOptions.StartTls);
                await smtpClient.AuthenticateAsync(_mailSettings.SmtpUser, _mailSettings.SmtpPass);
                await smtpClient.SendAsync(email);
                await smtpClient.DisconnectAsync(true);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message, ex);
            }
        }


        //Diseña base de los link, lo ideal seria solo en boron pero solo por las dudas manda el link tambien
        public string HtmlBodyCreateDefault(string userName, string confirmationLink)
        {

            string htmlBody = $@"
            <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 30px; border: 1px solid #e0e0e0; border-radius: 10px; background-color: #ffffff;'>
                <div style='text-align: center; margin-bottom: 20px;'>
                    <h2 style='color: #0d6efd; margin: 0;'>RealStateApp</h2>
                </div>
    
                <h3 style='color: #333333;'>¡Hola, {userName}!</h3>
                <p style='color: #555555; font-size: 16px; line-height: 1.5;'>
                    Tu cuenta ha sido creada exitosamente. Para activarla y comenzar a interactuar con tus amigos, por favor haz clic en el siguiente botón:
                </p>
    
                <!-- CONTENEDOR DEL BOTÓN -->
                <div style='text-align: center; margin: 35px 0;'>
                    <a href='{confirmationLink}' 
                       style='background-color: #0d6efd; color: #ffffff; padding: 14px 28px; text-decoration: none; border-radius: 6px; display: inline-block; font-size: 16px; font-weight: bold;'>
                       Activar mi cuenta
                    </a>
                </div>
    
                <p style='color: #777777; font-size: 14px; line-height: 1.5;'>
                    Si el botón no funciona, copia y pega el siguiente enlace en tu navegador:<br>
                    <a href='{confirmationLink}' style='color: #0d6efd; word-break: break-all;'>{confirmationLink}</a>
                </p>
    
                <hr style='border: none; border-top: 1px solid #eeeeee; margin: 20px 0;'>
                <p style='color: #aaaaaa; font-size: 12px; text-align: center;'>
                    Este enlace expirará en 24 horas.<br>
                    Si no solicitaste este registro, puedes ignorar este correo.
                </p>
            </div>";

            return htmlBody;
        }

        public string HtmlBodyResetDefault(string userName, string resetLink)
        {
            string htmlBody = $@"
            <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 30px; border: 1px solid #e0e0e0; border-radius: 10px; background-color: #ffffff;'>
                <div style='text-align: center; margin-bottom: 20px;'>
                    <h2 style='color: #0d6efd; margin: 0;'>RealStateApp</h2>
                </div>
    
                <h3 style='color: #333333;'>¡Hola, {userName}!</h3>
                <p style='color: #555555; font-size: 16px; line-height: 1.5;'>
                    Hemos recibido una solicitud para restablecer la contraseña de tu cuenta en LinkUp Pro. Haz clic en el botón de abajo para crear una nueva contraseña:
                </p>
    
                <!-- CONTENEDOR DEL BOTÓN -->
                <div style='text-align: center; margin: 35px 0;'>
                    <a href='{resetLink}' 
                       style='background-color: #0d6efd; color: #ffffff; padding: 14px 28px; text-decoration: none; border-radius: 6px; display: inline-block; font-size: 16px; font-weight: bold;'>
                       Restablecer contraseña
                    </a>
                </div>
    
                <p style='color: #777777; font-size: 14px; line-height: 1.5;'>
                    Si el botón no funciona, copia y pega el siguiente enlace en tu navegador:<br>
                    <a href='{resetLink}' style='color: #0d6efd; word-break: break-all;'>{resetLink}</a>
                </p>
    
                <hr style='border: none; border-top: 1px solid #eeeeee; margin: 20px 0;'>
                <p style='color: #aaaaaa; font-size: 12px; text-align: center;'>
                    Por motivos de seguridad, este enlace expirará en <strong>1 hora</strong>.<br>
                    Si no solicitaste restablecer tu contraseña, puedes ignorar este correo con tranquilidad. Tu cuenta sigue estando segura.
                </p>
            </div>";

            return htmlBody;
        }
    }
}

