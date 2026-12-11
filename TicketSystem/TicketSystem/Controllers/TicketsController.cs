using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketSystem.DTOs.Tickets;
using TicketSystem.Enums;
using TicketSystem.Interfaces;

namespace TicketSystem.Controllers
{
    [ApiController]
    [Route("api/tickets")]
    [Authorize] // every endpoint needs a valid JWT
    public class TicketsController : ControllerBase
    {
        private readonly ITicketService _ticketService;

        public TicketsController(ITicketService ticketService)
        {
            _ticketService = ticketService;
        }

        // The logged-in user's id comes from the validated JWT, never from the client.
        private int CurrentUserId
        {
            get
            {
                var idText = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return int.Parse(idText!);
            }
        }

        private bool IsAdmin
        {
            get
            {
                return User.IsInRole(nameof(UserRole.Admin));
            }
        }

        /// <summary>Tickets of the logged-in user only (filter by status, paged).</summary>
        [HttpGet("my")]
        public async Task<ActionResult<PagedTicketResponse>> GetMyTickets([FromQuery] TicketQueryRequest query, CancellationToken ct)
        {
            var result = await _ticketService.GetMyTicketsAsync(CurrentUserId, query, ct);
            return Ok(result);
        }

        /// <summary>All tickets in the system (Admin only).</summary>
        [HttpGet]
        [Authorize(Roles = nameof(UserRole.Admin))]
        public async Task<ActionResult<PagedTicketResponse>> GetAllTickets([FromQuery] TicketQueryRequest query, CancellationToken ct)
        {
            var result = await _ticketService.GetAllTicketsAsync(query, ct);
            return Ok(result);
        }

        /// <summary>One ticket. 404 if it does not exist or is not yours (Admin can see any).</summary>
        [HttpGet("{id:int}")]
        public async Task<ActionResult<TicketResponse>> GetById(int id, CancellationToken ct)
        {
            var ticket = await _ticketService.GetByIdAsync(id, CurrentUserId, IsAdmin, ct);
            return Ok(ticket);
        }

        /// <summary>Create a ticket. Status starts as Open and the owner is the logged-in user.</summary>
        [HttpPost]
        public async Task<ActionResult<TicketResponse>> Create(TicketRequest request, CancellationToken ct)
        {
            var ticket = await _ticketService.CreateAsync(CurrentUserId, request, ct);
            return CreatedAtAction(nameof(GetById), new { id = ticket.Id }, ticket);
        }

        /// <summary>Edit title/description of your own ticket while it is Open.</summary>
        [HttpPut("{id:int}")]
        public async Task<ActionResult<TicketResponse>> Update(int id, TicketRequest request, CancellationToken ct)
        {
            var ticket = await _ticketService.UpdateAsync(id, CurrentUserId, request, ct);
            return Ok(ticket);
        }

        /// <summary>Change the status of any ticket (Admin only).</summary>
        [HttpPatch("{id:int}/status")]
        [Authorize(Roles = nameof(UserRole.Admin))]
        public async Task<ActionResult<TicketResponse>> UpdateStatus(int id, UpdateTicketStatusRequest request, CancellationToken ct)
        {
            var ticket = await _ticketService.UpdateStatusAsync(id, request.Status!.Value, ct);
            return Ok(ticket);
        }
    }
}
