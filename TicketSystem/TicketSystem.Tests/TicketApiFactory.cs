using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TicketSystem.Data;

namespace TicketSystem.Tests
{
    /// <summary>
    /// Starts the real API in memory (real middleware, JWT, controllers, services)
    /// but swaps SQL Server for an in-memory SQLite database.
    /// The seeder runs on startup, so the Admin account exists in every test.
    /// </summary>
    public class TicketApiFactory : WebApplicationFactory<Program>
    {
        // Test settings. They are set as environment variables, which the app reads at startup,
        // so the tests do not depend on appsettings.json or on anybody's user secrets.
        static TicketApiFactory()
        {
            Environment.SetEnvironmentVariable("Jwt__Key", "TEST-ONLY-key-for-integration-tests-0123456789");
            Environment.SetEnvironmentVariable("SeedAdmin__Email", "admin@example.com");
            Environment.SetEnvironmentVariable("SeedAdmin__Password", "Admin@12345");
        }

        // An in-memory SQLite database lives only as long as its connection stays open.
        private readonly SqliteConnection _connection = new("DataSource=:memory:");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            _connection.Open();

            builder.ConfigureServices(services =>
            {
                // Remove the SQL Server DbContext registration and use SQLite instead.
                var existing = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                if (existing != null)
                {
                    services.Remove(existing);
                }

                services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _connection.Dispose();
            }
        }
    }
}
