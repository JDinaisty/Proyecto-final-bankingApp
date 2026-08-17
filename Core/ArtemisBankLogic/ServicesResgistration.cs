using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.Services;
using Core.Application.Interfaces.Services;
using Core.Application.Services;
using FluentValidation;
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
            services.AddScoped<ICashierTransactionService, CashierTransactionService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<ICreditCardService, CreditCardService>();
            return services;
        }
    }
}