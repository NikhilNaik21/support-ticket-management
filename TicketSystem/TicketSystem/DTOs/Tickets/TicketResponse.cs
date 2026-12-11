using TicketSystem.Enums;

namespace TicketSystem.DTOs.Tickets
{
    public class CreatedByResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }


    public class TicketResponse
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public TicketStatus Status { get; set; }
        public CreatedByResponse CreatedBy { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
