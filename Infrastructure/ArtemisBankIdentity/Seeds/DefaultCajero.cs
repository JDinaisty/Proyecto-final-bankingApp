using Microsoft.AspNetCore.Identity;
using Core.Domain.Enums;
using Identity.Entities;
using System.Threading.Tasks;

namespace Identity.Seeds
{
    public static class DefaultCajero
    {
        public static async Task SeedAsync(UserManager<ApplicationUser> userManager)
        {
            // 1. Buscamos al usuario por el username real que le vas a poner
            string userTarget = "cajero";
            var existingUser = await userManager.FindByNameAsync(userTarget);

            if (existingUser == null)
            {
                ApplicationUser user = new()
                {
                    FirstName = "Cajero",
                    LastName = "Principal",
                    Email = "cajero@artemis.com",
                    UserName = userTarget,
                    EmailConfirmed = true,
                    IsActiveAccount = true,
                    Identification = "00000000002",
                    Role = Roles.Cajero.ToString()
                };

                var result = await userManager.CreateAsync(user, "Sabiel77xz#");

                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, Roles.Cajero.ToString());
                }
            }
            else
            {
                // 2. VACUNA: Si el usuario se creó antes pero el error no dejó ponerle el rol, se lo ponemos ahora
                if (!await userManager.IsInRoleAsync(existingUser, Roles.Cajero.ToString()))
                {
                    await userManager.AddToRoleAsync(existingUser, Roles.Cajero.ToString());
                }
            }
        }
    }
}