using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.Interfaces.Services.Casher;
using ArtemisBankLogic.Interfaces.Services.Client;
using ArtemisBankLogic.Services;
using ArtemisBankLogic.Services.Admin;
using ArtemisBankLogic.Services.Cashier;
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
            services.AddTransient<IDashboardService, DashboardService>();
            services.AddTransient<ILoanService, LoanService>();
            services.AddTransient<ISavingsAccountService, SavingsAccountService>();
            services.AddTransient<IClientTransactionService, ClientTransactionService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<ICreditCardService, CreditCardService>();
            services.AddTransient<ICashAdvanceService, CashAdvanceService>();
            services.AddTransient<IBeneficiaryService, BeneficiaryService>();
            services.AddScoped<ICashierDepositService, CashierDepositService>();
            services.AddScoped<ICashierCreditCardPaymentService, CashierCreditCardPaymentService>();
            services.AddScoped<ICashierThirdPartyTransferService, CashierThirdPartyTransferService>();
            services.AddScoped<ICashierWithdrawalService, CashierWithdrawalService>();
            services.AddTransient<ICashierLoanPaymentService, CashierLoanPaymentService>();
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