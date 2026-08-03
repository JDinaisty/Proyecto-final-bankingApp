using Application.Interfaces.Generics;
using Core.Infrastructure.Data;
using Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Identity
{
    public static class ServicesResgistration
    {
        public static void AddPersistenceLayerIocForWebApp(this IServiceCollection services, IConfiguration config)
        {
            #region Generic Repositories (OBLIGATORIO)
            // Al ser genéricos, se usa 'typeof' sin especificar la entidad.
            // Esto le dice al programa: "Si alguien pide IGenericReadRepository de X entidad, entrégale un GenericRepository de X entidad"
            services.AddScoped(typeof(IGenericReadRepository<>), typeof(GenericRepository<>));
            services.AddScoped(typeof(IGenericWriteRepository<>), typeof(GenericRepository<>));

            // Repositorio para tablas puente (Muchos a Muchos)
            services.AddScoped(typeof(IGenericManyToManyRepository<>), typeof(GenericManyToManyRepository<>));
            #endregion

            #region Specific Repositories
            // Aquí van los repositorios que NO son genéricos

            #endregion
        }

        private static void GeneralConfiguration(IServiceCollection services, IConfiguration config)
        {
            #region
            if (config.GetValue<bool>("UseMemoryDatabase"))
            {
                services.AddDbContext<AppDBContext>(opt =>
                                    opt.UseInMemoryDatabase("AppDb"));
            }
            else
            {
                var connectionString = config.GetConnectionString("DefaultConnection");
                services.AddDbContext<AppDBContext>(

                    (ServiceProvider, opt) =>
                    {
                        opt.EnableSensitiveDataLogging();
                        opt.UseSqlServer(connectionString,
                            mbox => mbox.MigrationsAssembly(typeof(AppDBContext).Assembly.FullName));
                    },
                    contextLifetime: ServiceLifetime.Scoped,
                    optionsLifetime: ServiceLifetime.Scoped

                );

            }
            #endregion
        }
    }
}