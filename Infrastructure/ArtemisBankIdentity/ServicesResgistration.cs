using ArtemisBankLogic.Interfaces.Identiti;
using Core.Application.Interfaces.Identiti;
using Core.Application.Interfaces.Identity;
using Identity.Contexts;
using Identity.Entities;
using Identity.Seeds;
using Identity.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Identity
{
    public static class ServicesResgistration
    {
        public static void AddIdentityLayerIocForWenApp(this IServiceCollection services, IConfiguration config)
        {
            GeneralConfiguration(services, config);

            #region Identity

            services.Configure<IdentityOptions>(opt =>
            {
                opt.Password.RequiredLength = 8;
                opt.Password.RequireDigit = true;
                opt.Password.RequireNonAlphanumeric = true;
                opt.Password.RequireLowercase = true;
                opt.Password.RequireUppercase = true;

                opt.Lockout.MaxFailedAccessAttempts = 5;
                opt.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

                opt.User.RequireUniqueEmail = true;
            });

            services.AddIdentityCore<ApplicationUser>()
                    .AddRoles<IdentityRole>()
                    .AddSignInManager()
                    .AddEntityFrameworkStores<IdentityContext>()
                    .AddTokenProvider<DataProtectorTokenProvider<ApplicationUser>>(TokenOptions.DefaultProvider);

            services.Configure<DataProtectionTokenProviderOptions>(opt =>
                {
                    opt.TokenLifespan = TimeSpan.FromDays(7);
                });

            services.AddAuthentication(opt =>
                {
                    opt.DefaultScheme = IdentityConstants.ApplicationScheme;
                    opt.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
                    opt.DefaultSignInScheme = IdentityConstants.ApplicationScheme;

                }).AddCookie(IdentityConstants.ApplicationScheme, opt => 
                    {
                        opt.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                        opt.SlidingExpiration = true;
                        opt.LoginPath = "/Login";
                        opt.AccessDeniedPath = "/Login/AccessDenied";
                        opt.Events = new CookieAuthenticationEvents
                        {
                            OnSigningIn = context =>
                            {
                                // Si el usuario marcó "Mantener sesión", cambiamos la expiración a 7 días
                                if (context.Properties.IsPersistent)
                                {
                                    context.Properties.ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7);
                                }
                                return Task.CompletedTask;
                            }
                        };
                    });

            #region Services
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<ICredentialRecoveryService, CredentialRecoveryService>();
            services.AddScoped<IUserManagementService, UserManagementService>();
            services.AddScoped<IUserQueriesService, UserQueriesService>();
            services.AddScoped<IUserStatusService, UserStatusService>();
            services.AddTransient<IApiAuthenticationService, ApiAuthenticationService>();
            #endregion
            #endregion
        }

        public static async Task RunIdentitySeedAsync(this IServiceProvider service)
        {
            using var scope = service.CreateScope();

            var serviceProvider = scope.ServiceProvider;
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            await DefaultRoles.SeedAsync(roleManager);
            await DefaultCliente.SeedAsync(userManager);
            await DefaultAdminUser.SeedAsync(userManager);
            await DefaultCajero.SeedAsync(userManager);
            await DefaultCommerceUser.SeedAsync(userManager);
        }

        private static void GeneralConfiguration(IServiceCollection services, IConfiguration config) 
        {
            #region
            if (config.GetValue<bool>("UseMemoryDatabase"))
            {
                services.AddDbContext<IdentityContext>(opt =>
                                    opt.UseInMemoryDatabase("AppDb"));
            }
            else
            {
                var connectionString = config.GetConnectionString("DefaultConnection");
                services.AddDbContext<IdentityContext>(

                    (ServiceProvider, opt) =>
                    {
                        opt.EnableSensitiveDataLogging();
                        opt.UseSqlServer(connectionString,
                            mbox => mbox.MigrationsAssembly(typeof(IdentityContext).Assembly.FullName));
                    },
                    contextLifetime: ServiceLifetime.Scoped,
                    optionsLifetime: ServiceLifetime.Scoped

                );

            }
            #endregion
        }
    }
}
