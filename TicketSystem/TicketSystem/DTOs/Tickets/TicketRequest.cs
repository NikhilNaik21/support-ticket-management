using System.ComponentModel.DataAnnotations;

namespace TicketSystem.DTOs.Tickets
{
    public class TicketRequest
    {
        [Required, MaxLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required, MaxLength(2000)]
        public string Description { get; set; } = string.Empty;
    }
}
