using Application.Interfaces.Services;
using Domain.ValueObjects;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.ExternalServices;

namespace Infrastructure.Shared
{
    public static class ServiceResgistration
    {
        public static void AddSharedLayerIoc(this IServiceCollection services, IConfiguration config)
        {
            #region Configuratios
            services.Configure<MailSettings>(config.GetSection("MailSrttings"));
            #endregion

            #region Services IoC
            services.AddScoped<IEmailService, EmailService>();
            #endregion
        }
    }
}