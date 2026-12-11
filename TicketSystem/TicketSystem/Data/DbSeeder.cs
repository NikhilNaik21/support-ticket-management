using Microsoft.EntityFrameworkCore;
using TicketSystem.Enums;
using TicketSystem.Models;

namespace TicketSystem.Data
{
    /// <summary>
    /// Runs on every startup: applies migrations, then creates the Admin account
    /// ONLY if no Admin exists yet. Safe to run repeatedly.
    /// </summary>
    public static class DbSeeder
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

            // Real app (SQL Server): apply EF migrations.
            // Anything else (SQLite used by the tests): create the schema straight from the model.
            if (db.Database.IsSqlServer())
            {
                await db.Database.MigrateAsync();
            }
            else
            {
                await db.Database.EnsureCreatedAsync();
            }

            // Admin already exists -> nothing to do
            var adminExists = await db.Users.AnyAsync(u => u.Role == UserRole.Admin);
            if (adminExists)
            {
                return;
            }

            // Read the admin details from appsettings.json (section "SeedAdmin")
            var name = config["SeedAdmin:Name"] ?? "System Admin";
            var email = (config["SeedAdmin:Email"] ?? "admin@example.com").Trim().ToLowerInvariant();
            var password = config["SeedAdmin:Password"];

            if (string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("No Admin exists and SeedAdmin:Password is not set - admin was not created.");
                return;
            }

            var emailUsed = await db.Users.AnyAsync(u => u.Email == email);
            if (emailUsed)
            {
                logger.LogWarning("Cannot create admin: a non-admin user already uses {Email}.", email);
                return;
            }

            var admin = new User
            {
                Name = name,
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                Role = UserRole.Admin
            };

            db.Users.Add(admin);
            await db.SaveChangesAsync();

            logger.LogInformation("Created admin account {Email}.", email);
        }
    }
}