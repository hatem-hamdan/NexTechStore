using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using NexTechStoreDataAccess.Context;
using NexTechStoreDataAccess.Entities;

namespace NexTechStore;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        NexTechStoreDbContext context,
        IPasswordHasher<User> passwordHasher,
        IConfiguration configuration)
    {
        // The SQL script creates the database and basic demo data first.
        // This method only makes sure demo account passwords are real hashes.
        if (!await context.Roles.AnyAsync())
        {
            context.Roles.AddRange(
                new Role { Name = "Admin" },
                new Role { Name = "Customer" });

            await context.SaveChangesAsync();
        }

        Role? adminRole = await context.Roles.FirstOrDefaultAsync(x => x.Name == "Admin");
        Role? customerRole = await context.Roles.FirstOrDefaultAsync(x => x.Name == "Customer");

        if (adminRole == null || customerRole == null)
        {
            throw new InvalidOperationException("Required roles were not found.");
        }

        string adminPassword = configuration["DemoAccounts:AdminPassword"] ?? "Admin@12345";
        string customerPassword = configuration["DemoAccounts:CustomerPassword"] ?? "Customer@12345";

        await EnsureDemoUserAsync(
            context,
            passwordHasher,
            "admin@nextech.sa",
            "مدير المتجر",
            "0500000000",
            adminRole,
            adminPassword);

        await EnsureDemoUserAsync(
            context,
            passwordHasher,
            "customer@nextech.sa",
            "عميل تجريبي",
            "0500000001",
            customerRole,
            customerPassword);
    }

    private static async Task EnsureDemoUserAsync(
        NexTechStoreDbContext context,
        IPasswordHasher<User> passwordHasher,
        string email,
        string fullName,
        string phone,
        Role role,
        string password)
    {
        User? user = await context.Users.FirstOrDefaultAsync(x => x.Email == email);

        if (user == null)
        {
            user = new User
            {
                Email = email,
                FullName = fullName,
                Phone = phone,
                RoleId = role.Id,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            user.PasswordHash = passwordHasher.HashPassword(user, password);
            context.Users.Add(user);
            await context.SaveChangesAsync();
            return;
        }

        if (user.PasswordHash == "REPLACE_WITH_ASPNET_CORE_PASSWORD_HASH")
        {
            user.PasswordHash = passwordHasher.HashPassword(user, password);
            await context.SaveChangesAsync();
        }
    }
}
