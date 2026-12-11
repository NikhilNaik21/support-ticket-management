namespace TicketSystem.DTOs.Tickets
{
    public class PagedTicketResponse
    {
        public int PageNumber { get; set; }

        public int PageSize { get; set; } 

        public int TotalCount { get; set; }

        public List<TicketResponse> Tickets { get; set; } = new List<TicketResponse>();
    }
}
