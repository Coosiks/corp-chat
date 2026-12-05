// Data/SeedData.cs
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using ChatServer.Models;

namespace ChatServer.Data;

public static class SeedData
{
    public static async Task Initialize(IServiceProvider serviceProvider)
    {
        using var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = serviceProvider.GetService<IConfiguration>();

        // Создаём роли
        string[] roleNames = { "Admin", "User" };
        foreach (var roleName in roleNames)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        // Создаём администратора по умолчанию (можно переопределить через Seed__AdminEmail / Seed__AdminPassword)
        var adminEmail = configuration?["Seed:AdminEmail"] ?? "admin@company.local";
        var adminPassword = configuration?["Seed:AdminPassword"] ?? "Admin123!";

        if (await userManager.FindByNameAsync(adminEmail) == null)
        {
            var admin = new ApplicationUser { UserName = adminEmail, Email = adminEmail, EmailConfirmed = true };
            var result = await userManager.CreateAsync(admin, adminPassword);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, "Admin");
            }
        }
        else
        {
            var admin = await userManager.FindByNameAsync(adminEmail);
            if (admin != null && !await userManager.IsInRoleAsync(admin, "Admin"))
            {
                await userManager.AddToRoleAsync(admin, "Admin");
            }
        }
    }
}