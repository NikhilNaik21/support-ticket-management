using System.ComponentModel.DataAnnotations;
using TicketSystem.Enums;

namespace TicketSystem.DTOs.Tickets
{
    public class TicketQueryRequest
    {
        public TicketStatus? Status { get; set; }

        [Range(1, 100000)]
        public int PageNumber { get; set; } = 1;

        [Range(1, 100)]
        public int PageSize { get; set; } = 10;
    }
}
