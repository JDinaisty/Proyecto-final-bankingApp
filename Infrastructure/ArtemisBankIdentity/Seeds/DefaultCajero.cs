using Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Core.Domain.Enums;
using Identity.Entities;

namespace Identity.Seeds
{
    public static class DefaultCajero
    {
        public static async Task SeedAsync(UserManager<ApplicationUser> userManager)
        {
            string emailTarget = "sabielmendez5@gmail.com";

            // Buscamos directamente si ya existe este usuario por su correo
            var existingUser = await userManager.FindByEmailAsync(emailTarget);

            if (existingUser == null)
            {
                ApplicationUser user = new()
                {
                    FirstName = "Cajero",
                    LastName = "Principal",
                    Email = "cajero@artemis.com",
                    UserName = "cajero",
                    EmailConfirmed = true,
                    IsActiveAccount = true,
                    Identification = "00000000002",
                    Role = Roles.Cajero.ToString()
                };

                // Creamos el usuario e inyectamos el hash de la contraseña una sola vez
                var result = await userManager.CreateAsync(user, "Sabiel77xz#");

                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, Roles.Cajero.ToString());
                }
            }
        }

    }
}
