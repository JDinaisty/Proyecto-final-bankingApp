using Core.Domain.Enums;
using Identity.Entities;
using Microsoft.AspNetCore.Identity;

namespace Identity.Seeds
{
    public static class DefaultAdminUser
    {
        public static async Task SeedAsync(UserManager<ApplicationUser> userManager)
        {
            ApplicationUser user = new()
            {
                FirstName = "Admin",
                LastName = "Principal",
                Email = "admin@artemis.com",
                UserName = "admin",
                EmailConfirmed = true,
                IsActiveAccount = true,
                Identification = "00000000001",
                Role = Roles.Administrador.ToString()
            };

            if (userManager.Users.All(u => u.Id != user.Id))
            {
                var entityUser = await userManager.FindByEmailAsync(user.Email);
                if (entityUser == null)
                {
                    await userManager.CreateAsync(user, "123Admin#");
                    await userManager.AddToRoleAsync(user, Roles.Administrador.ToString());
                }
            }

        }
    }
}
