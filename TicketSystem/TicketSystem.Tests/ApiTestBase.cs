using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TicketSystem.DTOs.Auth;
using TicketSystem.DTOs.Tickets;

namespace TicketSystem.Tests
{
    /// <summary>Shared helpers: create users, log in, create tickets.</summary>
    public abstract class ApiTestBase : IClassFixture<TicketApiFactory>
    {
        // Same settings as the API: camelCase + enums as strings.
        protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        // Seeded by DbSeeder from appsettings.json (SeedAdmin section).
        private const string AdminEmail = "admin@example.com";
        private const string AdminPassword = "Admin@12345";

        private readonly TicketApiFactory _factory;

        protected ApiTestBase(TicketApiFactory factory)
        {
            _factory = factory;
        }

        protected HttpClient CreateAnonymousClient() => _factory.CreateClient();

        /// <summary>Registers a brand-new random user and returns a client logged in as that user.</summary>
        protected async Task<HttpClient> CreateUserClientAsync()
        {
            var email = $"user-{Guid.NewGuid():N}@test.com";
            const string password = "Password123!";

            var anon = CreateAnonymousClient();
            var register = await anon.PostAsJsonAsync("/api/auth/register",
                new RegisterRequest { Name = "Test User", Email = email, Password = password });
            Assert.Equal(System.Net.HttpStatusCode.Created, register.StatusCode);

            return await LoginAsync(email, password);
        }

        /// <summary>Logs in as the seeded Admin.</summary>
        protected Task<HttpClient> CreateAdminClientAsync() => LoginAsync(AdminEmail, AdminPassword);

        private async Task<HttpClient> LoginAsync(string email, string password)
        {
            var client = CreateAnonymousClient();
            var response = await client.PostAsJsonAsync("/api/auth/login",
                new LoginRequest { Email = email, Password = password });
            response.EnsureSuccessStatusCode();

            var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(Json);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);
            return client;
        }

        protected static async Task<TicketResponse> CreateTicketAsync(HttpClient client, string title = "Printer is broken")
        {
            var response = await client.PostAsJsonAsync("/api/tickets",
                new TicketRequest { Title = title, Description = "It does not print anything." });
            Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);

            return (await response.Content.ReadFromJsonAsync<TicketResponse>(Json))!;
        }

        protected static Task<HttpResponseMessage> SetStatusAsync(HttpClient client, int ticketId, string status)
            => client.PatchAsJsonAsync($"/api/tickets/{ticketId}/status", new { status });
    }
}
