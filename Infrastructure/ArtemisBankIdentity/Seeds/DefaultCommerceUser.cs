using Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Core.Domain.Enums;

namespace Identity.Seeds
{
    public static class DefaultCommerceUser
    {
        public static async Task SeedAsync(UserManager<ApplicationUser> userManager)
        {
            string emailTarget = "comercio@artemis.com";

            var existingUser = await userManager.FindByEmailAsync(emailTarget);

            if (existingUser == null)
            {
                ApplicationUser user = new()
                {
                    FirstName = "Comercio",
                    LastName = "Principal",
                    Email = emailTarget,
                    UserName = "comercio",
                    EmailConfirmed = true,
                    IsActiveAccount = true,
                    Identification = "00000000004",
                    Role = Roles.Comercio.ToString()
                };

                var result = await userManager.CreateAsync(user, "Sabiel77xz#");

                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, Roles.Comercio.ToString());
                }
            }
        }
    }
}