using Application.DTOs;
using Application.Interfaces.Services;
using Domain.ValueObjects;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using System;
using System.Threading.Tasks;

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

        // Diseño para MVC (Web App - Links)
        public string HtmlBodyCreateDefault(string userName, string confirmationLink)
        {
            return $@"
            <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 30px; border: 1px solid #e0e0e0; border-radius: 10px; background-color: #ffffff;'>
                <div style='text-align: center; margin-bottom: 20px;'><h2 style='color: #0d6efd; margin: 0;'>ArtemisBank Pro</h2></div>
                <h3 style='color: #333333;'>¡Hola, {userName}!</h3>
                <p style='color: #555555; font-size: 16px;'>Tu cuenta ha sido creada exitosamente. Para activarla, por favor haz clic en el siguiente botón:</p>
                <div style='text-align: center; margin: 35px 0;'>
                    <a href='{confirmationLink}' style='background-color: #0d6efd; color: #ffffff; padding: 14px 28px; text-decoration: none; border-radius: 6px; display: inline-block; font-weight: bold;'>Activar mi cuenta</a>
                </div>
                <p style='color: #777777; font-size: 14px;'>Si el botón no funciona, copia y pega este enlace: <a href='{confirmationLink}'>{confirmationLink}</a></p>
                <hr style='border: none; border-top: 1px solid #eeeeee; margin: 20px 0;'>
                <p style='color: #aaaaaa; font-size: 12px; text-align: center;'>Este enlace expirará en 24 horas.</p>
            </div>";
        }

        public string HtmlBodyResetDefault(string userName, string resetLink)
        {
            return $@"
           <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 30px; border: 1px solid #e0e0e0; border-radius: 10px; background-color: #ffffff;'>
                <div style='text-align: center; margin-bottom: 20px;'><h2 style='color: #0d6efd; margin: 0;'>ArtemisBank Pro</h2></div>
                <h3 style='color: #333333;'>Hola {userName},</h3>
                <p style='color: #555555; font-size: 16px;'>Hemos recibido una solicitud para restablecer la contraseña de su cuenta.</p>
                <p style='color: #555555; font-size: 16px;'>Para continuar, haga clic en el siguiente enlace:</p>
                <div style='text-align: center; margin: 35px 0;'>
                    <a href='{resetLink}' style='background-color: #0d6efd; color: #ffffff; padding: 14px 28px; text-decoration: none; border-radius: 6px; display: inline-block; font-weight: bold;'>Restablecer contraseña</a>
                </div>
                <p style='color: #777777; font-size: 14px;'>Si el botón no funciona, copia y pega este enlace:<br><a href='{resetLink}'>{resetLink}</a></p>
                <hr style='border: none; border-top: 1px solid #eeeeee; margin: 20px 0;'>
                <p style='color: #aaaaaa; font-size: 12px; text-align: center;'>Este enlace tendrá una vigencia de 30 minutos.</p>
                <p style='color: #aaaaaa; font-size: 12px; text-align: center;'>Si usted no solicitó este cambio, ignore este mensaje.</p>
            </div>";
        }

        // =========================================================
        // NUEVOS DISEÑOS EXCLUSIVOS PARA API (Envían Token crudo)
        // =========================================================

        public string HtmlBodyCreateForApi(string userName, string token)
        {
            return $@"
            <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 30px; border: 1px solid #e0e0e0; border-radius: 10px; background-color: #ffffff;'>
                <div style='text-align: center; margin-bottom: 20px;'><h2 style='color: #0d6efd; margin: 0;'>ArtemisBank Pro API</h2></div>
                <h3 style='color: #333333;'>¡Hola, {userName}!</h3>
                <p style='color: #555555; font-size: 16px;'>Usa el siguiente token de seguridad en la aplicación para verificar tu cuenta:</p>
                <div style='text-align: center; margin: 35px 0; background-color: #f8f9fa; padding: 20px; border-radius: 8px; border: 1px dashed #cccccc;'>
                    <span style='font-family: monospace; font-size: 24px; font-weight: bold; color: #0d6efd; word-break: break-all;'>{token}</span>
                </div>
                <hr style='border: none; border-top: 1px solid #eeeeee; margin: 20px 0;'>
                <p style='color: #aaaaaa; font-size: 12px; text-align: center;'>Este token expirará en 24 horas.</p>
            </div>";
        }

        public string HtmlBodyResetForApi(string userName, string token)
        {
            return $@"
            <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 30px; border: 1px solid #e0e0e0; border-radius: 10px; background-color: #ffffff;'>
                <div style='text-align: center; margin-bottom: 20px;'><h2 style='color: #0d6efd; margin: 0;'>ArtemisBank Pro API</h2></div>
                <h3 style='color: #333333;'>¡Hola, {userName}!</h3>
                <p style='color: #555555; font-size: 16px;'>Se solicitó un restablecimiento de contraseña. Usa este token de seguridad para cambiarla:</p>
                <div style='text-align: center; margin: 35px 0; background-color: #fff3cd; padding: 20px; border-radius: 8px; border: 1px dashed #ffc107;'>
                    <span style='font-family: monospace; font-size: 24px; font-weight: bold; color: #856404; word-break: break-all;'>{token}</span>
                </div>
                <hr style='border: none; border-top: 1px solid #eeeeee; margin: 20px 0;'>
                <p style='color: #aaaaaa; font-size: 12px; text-align: center;'>Este token expirará en 1 hora.</p>
            </div>";
        }
    }
}