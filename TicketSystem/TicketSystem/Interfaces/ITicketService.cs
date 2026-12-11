using TicketSystem.DTOs.Tickets;
using TicketSystem.Enums;

namespace TicketSystem.Interfaces
{
    public interface ITicketService
    {
        Task<TicketResponse> CreateAsync(int userId, TicketRequest request, CancellationToken ct);

        /// <summary>Tickets created by the given user only.</summary>
        Task<PagedTicketResponse> GetMyTicketsAsync(int userId, TicketQueryRequest query, CancellationToken ct);

        /// <summary>Every ticket in the system (Admin only - enforced in the controller).</summary>
        Task<PagedTicketResponse> GetAllTicketsAsync(TicketQueryRequest query, CancellationToken ct);

        /// <summary>Admin sees any ticket, a User only their own. Otherwise throws NotFoundException.</summary>
        Task<TicketResponse> GetByIdAsync(int ticketId, int userId, bool isAdmin, CancellationToken ct);

        /// <summary>Owner edits title/description while the ticket is Open.</summary>
        Task<TicketResponse> UpdateAsync(int ticketId, int userId, TicketRequest request, CancellationToken ct);

        /// <summary>Change status (Admin only - enforced in the controller).</summary>
        Task<TicketResponse> UpdateStatusAsync(int ticketId, TicketStatus status, CancellationToken ct);
    }
}
