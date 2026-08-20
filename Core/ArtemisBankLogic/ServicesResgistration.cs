using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.Interfaces.Services.Casher;
using ArtemisBankLogic.Interfaces.Services.Client;
using ArtemisBankLogic.Services;
using ArtemisBankLogic.Services.Admin;
using ArtemisBankLogic.Services.Client;
using Core.Application.Interfaces.Services;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Application
{
    public static class ServiceRegistration
    {
        public static IServiceCollection AddApplicationLayer(this IServiceCollection services)
        {
            services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

            // --- SERVICIOS SCOPED (Recomendados para lógica de negocio y base de datos) ---
            // Todos los servicios que modifican datos o procesan dinero deben compartir el mismo ciclo del DbContext.
            services.AddScoped<ILoanService, LoanService>();
            services.AddScoped<ISavingsAccountService, SavingsAccountService>();
            services.AddScoped<IClientTransactionService, ClientTransactionService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<ICreditCardService, CreditCardService>();
            services.AddScoped<ICashAdvanceService, CashAdvanceService>();
            services.AddScoped<IBeneficiaryService, BeneficiaryService>();
            services.AddScoped<ITransactionProcessingService, TransactionProcessingService>();

            // Servicios específicos de Caja (Mantener consistencia en la ventanilla)
            services.AddScoped<ICashierDepositService, CashierDepositService>();
            services.AddScoped<ICashierCreditCardPaymentService, CashierCreditCardPaymentService>();
            services.AddScoped<ICashierThirdPartyTransferService, CashierThirdPartyTransferService>();
            services.AddScoped<ICashierWithdrawalService, CashierWithdrawalService>();
            services.AddScoped<ICashierLoanPaymentService, CashierLoanPaymentService>(); // <- Cambiado a Scoped

            // --- SERVICIOS TRANSIENT (Solo lectura o utilitarios sin estado) ---
            // Ideal para tableros que solo consultan datos agregados y no guardan cambios.
            services.AddTransient<IDashboardService, DashboardService>();
            services.AddTransient<ICommerceService, CommerceService>();
            services.AddMediatR(cfg =>
            {
                cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
                // Aquí registramos el Behavior de validación para interceptar las peticiones
                cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ArtemisBankLogic.Behaviors.ValidationBehavior<,>));
            });
            return services;
        }
    }
}
