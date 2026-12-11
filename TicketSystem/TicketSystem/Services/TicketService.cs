using Microsoft.EntityFrameworkCore;
using TicketSystem.Data;
using TicketSystem.DTOs.Tickets;
using TicketSystem.Enums;
using TicketSystem.Exceptions;
using TicketSystem.Interfaces;
using TicketSystem.Models;

namespace TicketSystem.Services
{
    public class TicketService : ITicketService
    {
        private readonly AppDbContext _db;

        public TicketService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<TicketResponse> CreateAsync(int userId, TicketRequest request, CancellationToken ct)
        {
            var now = DateTimeOffset.UtcNow;

            var ticket = new Ticket
            {
                Title = request.Title.Trim(),
                Description = request.Description.Trim(),
                Status = TicketStatus.Open,   // always Open when created
                CreatedById = userId,         // always the logged-in user
                CreatedAt = now,
                UpdatedAt = now
            };

            _db.Tickets.Add(ticket);
            await _db.SaveChangesAsync(ct);

            // Load the user so the response can include the creator's name.
            await _db.Entry(ticket).Reference(t => t.CreatedBy).LoadAsync(ct);

            return ToResponse(ticket);
        }

        public async Task<PagedTicketResponse> GetMyTicketsAsync(int userId, TicketQueryRequest query, CancellationToken ct)
        {
            // Only tickets created by this user.
            var myTickets = _db.Tickets.Where(t => t.CreatedById == userId);

            return await GetPageAsync(myTickets, query, ct);
        }

        public async Task<PagedTicketResponse> GetAllTicketsAsync(TicketQueryRequest query, CancellationToken ct)
        {
            return await GetPageAsync(_db.Tickets, query, ct);
        }

        public async Task<TicketResponse> GetByIdAsync(int ticketId, int userId, bool isAdmin, CancellationToken ct)
        {
            // Admin can see any ticket. A normal user can only see their own.
            // "Not found" and "not yours" give the same 404 on purpose.
            var ticket = await _db.Tickets
                .AsNoTracking()
                .Include(t => t.CreatedBy)
                .FirstOrDefaultAsync(t => t.Id == ticketId && (isAdmin || t.CreatedById == userId), ct);

            if (ticket == null)
            {
                throw new NotFoundException("Ticket not found.");
            }

            return ToResponse(ticket);
        }

        public async Task<TicketResponse> UpdateAsync(int ticketId, int userId, TicketRequest request, CancellationToken ct)
        {
            // Only the owner can edit - even an Admin gets 404 for someone else's ticket.
            var ticket = await _db.Tickets
                .Include(t => t.CreatedBy)
                .FirstOrDefaultAsync(t => t.Id == ticketId && t.CreatedById == userId, ct);

            if (ticket == null)
            {
                throw new NotFoundException("Ticket not found.");
            }

            if (ticket.Status != TicketStatus.Open)
            {
                throw new ConflictException("Only tickets with status Open can be edited.");
            }

            ticket.Title = request.Title.Trim();
            ticket.Description = request.Description.Trim();
            ticket.UpdatedAt = DateTimeOffset.UtcNow;

            await _db.SaveChangesAsync(ct);

            return ToResponse(ticket);
        }

        public async Task<TicketResponse> UpdateStatusAsync(int ticketId, TicketStatus status, CancellationToken ct)
        {
            var ticket = await _db.Tickets
                .Include(t => t.CreatedBy)
                .FirstOrDefaultAsync(t => t.Id == ticketId, ct);

            if (ticket == null)
            {
                throw new NotFoundException("Ticket not found.");
            }

            ticket.Status = status;
            ticket.UpdatedAt = DateTimeOffset.UtcNow;

            await _db.SaveChangesAsync(ct);

            return ToResponse(ticket);
        }

        // Shared by "my tickets" and "all tickets".
        // Filtering, counting and paging all happen in the database, not in memory.
        private async Task<PagedTicketResponse> GetPageAsync(IQueryable<Ticket> tickets, TicketQueryRequest query, CancellationToken ct)
        {
            tickets = tickets.AsNoTracking();

            // Optional status filter
            if (query.Status.HasValue)
            {
                tickets = tickets.Where(t => t.Status == query.Status.Value);
            }

            var totalCount = await tickets.CountAsync(ct);

            // Newest first, then skip the earlier pages and take one page.
            var rowsToSkip = (query.PageNumber - 1) * query.PageSize;

            var pageOfTickets = await tickets
                .Include(t => t.CreatedBy)
                .OrderByDescending(t => t.Id)
                .Skip(rowsToSkip)
                .Take(query.PageSize)
                .ToListAsync(ct);

            var ticketResponses = new List<TicketResponse>();
            foreach (var ticket in pageOfTickets)
            {
                ticketResponses.Add(ToResponse(ticket));
            }

            var response = new PagedTicketResponse();
            response.PageNumber = query.PageNumber;
            response.PageSize = query.PageSize;
            response.TotalCount = totalCount;
            response.Tickets = ticketResponses;
            return response;
        }

        // Converts the database Ticket into the object we send to the client.
        // Ticket.CreatedBy must already be loaded (Include) before calling this.
        private TicketResponse ToResponse(Ticket ticket)
        {
            var createdBy = new CreatedByResponse();
            createdBy.Id = ticket.CreatedBy.Id;
            createdBy.Name = ticket.CreatedBy.Name;

            var response = new TicketResponse();
            response.Id = ticket.Id;
            response.Title = ticket.Title;
            response.Description = ticket.Description;
            response.Status = ticket.Status;
            response.CreatedBy = createdBy;
            response.CreatedAt = ticket.CreatedAt.UtcDateTime;
            response.UpdatedAt = ticket.UpdatedAt.UtcDateTime;
            return response;
        }
    }
}
