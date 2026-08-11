using EventFlow.API.Entities;
using Microsoft.AspNetCore.Identity;

namespace EventFlow.API.Data;

public static class IdentityDataSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        foreach (var roleName in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        const string adminUserName = "admin";
        var adminUser = await userManager.FindByNameAsync(adminUserName);

        if (adminUser is null)
        {
            adminUser = new AppUser
            {
                UserName = adminUserName,
                Email = "admin@eventflow.local"
            };

            var createResult = await userManager.CreateAsync(adminUser, "Admin123!");

            if (createResult.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, Roles.User);
                await userManager.AddToRoleAsync(adminUser, Roles.Admin);
            }
        }
    }
}
