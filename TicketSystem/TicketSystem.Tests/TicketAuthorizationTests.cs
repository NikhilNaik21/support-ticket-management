using System.Net;
using System.Net.Http.Json;
using TicketSystem.DTOs.Auth;
using TicketSystem.DTOs.Tickets;
using TicketSystem.Enums;

namespace TicketSystem.Tests
{
    public class TicketAuthorizationTests : ApiTestBase
    {
        public TicketAuthorizationTests(TicketApiFactory factory) : base(factory) { }

        // ---- The 6 required scenarios ----

        [Fact] // 1
        public async Task Unauthenticated_request_cannot_access_protected_ticket_endpoints()
        {
            var client = CreateAnonymousClient();

            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/tickets/my")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/tickets")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/tickets/1")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await client.PostAsJsonAsync("/api/tickets", new TicketRequest { Title = "x", Description = "y" })).StatusCode);
        }

        [Fact] // 2
        public async Task User_cannot_read_another_users_ticket()
        {
            var owner = await CreateUserClientAsync();
            var other = await CreateUserClientAsync();
            var ticket = await CreateTicketAsync(owner);

            var response = await other.GetAsync($"/api/tickets/{ticket.Id}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact] // 3
        public async Task User_cannot_edit_another_users_ticket()
        {
            var owner = await CreateUserClientAsync();
            var other = await CreateUserClientAsync();
            var ticket = await CreateTicketAsync(owner, "Original title");

            var response = await other.PutAsJsonAsync($"/api/tickets/{ticket.Id}",
                new TicketRequest { Title = "Hacked", Description = "Hacked" });

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            // and the ticket is unchanged
            var check = await owner.GetFromJsonAsync<TicketResponse>($"/api/tickets/{ticket.Id}", Json);
            Assert.Equal("Original title", check!.Title);
        }

        [Fact] // 4
        public async Task User_cannot_change_ticket_status()
        {
            var user = await CreateUserClientAsync();
            var ticket = await CreateTicketAsync(user);

            var response = await SetStatusAsync(user, ticket.Id, "Closed");

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

            var check = await user.GetFromJsonAsync<TicketResponse>($"/api/tickets/{ticket.Id}", Json);
            Assert.Equal(TicketStatus.Open, check!.Status);
        }

        [Fact] // 5
        public async Task Admin_can_change_ticket_status()
        {
            var user = await CreateUserClientAsync();
            var admin = await CreateAdminClientAsync();
            var ticket = await CreateTicketAsync(user);

            var response = await SetStatusAsync(admin, ticket.Id, "InProgress");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var updated = await response.Content.ReadFromJsonAsync<TicketResponse>(Json);
            Assert.Equal(TicketStatus.InProgress, updated!.Status);
        }

        [Fact] // 6
        public async Task User_cannot_edit_their_own_closed_ticket()
        {
            var user = await CreateUserClientAsync();
            var admin = await CreateAdminClientAsync();
            var ticket = await CreateTicketAsync(user, "Original title");
            await SetStatusAsync(admin, ticket.Id, "Closed");

            var response = await user.PutAsJsonAsync($"/api/tickets/{ticket.Id}",
                new TicketRequest { Title = "New title", Description = "New description" });

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

            var check = await user.GetFromJsonAsync<TicketResponse>($"/api/tickets/{ticket.Id}", Json);
            Assert.Equal("Original title", check!.Title);
        }

        // ---- Extra checks ----
    
        [Fact]
        public async Task Registration_ignores_a_requested_Admin_role()
        {
            var client = CreateAnonymousClient();

            var response = await client.PostAsJsonAsync("/api/auth/register", new
            {
                name = "Sneaky",
                email = $"sneaky-{Guid.NewGuid():N}@test.com",
                password = "Password123!",
                role = "Admin"
            });

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var user = await response.Content.ReadFromJsonAsync<UserResponse>(Json);
            Assert.Equal("User", user!.Role);
        }


        [Fact]
        public async Task My_tickets_only_returns_my_tickets_with_paging_and_status_filter()
        {
            var user = await CreateUserClientAsync();
            var other = await CreateUserClientAsync();
            var admin = await CreateAdminClientAsync();

            var first = await CreateTicketAsync(user, "one");
            await CreateTicketAsync(user, "two");
            await CreateTicketAsync(user, "three");
            await CreateTicketAsync(other, "not mine");
            await SetStatusAsync(admin, first.Id, "Closed");

            var page2 = await user.GetFromJsonAsync<PagedTicketResponse>("/api/tickets/my?pageNumber=2&pageSize=2", Json);
            Assert.Equal(3, page2!.TotalCount);
            Assert.Single(page2.Tickets);

            var closed = await user.GetFromJsonAsync<PagedTicketResponse>("/api/tickets/my?status=Closed", Json);
            Assert.Equal(1, closed!.TotalCount);
            Assert.Equal("one", closed.Tickets[0].Title);
        }

        
    }
}
