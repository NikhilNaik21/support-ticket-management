namespace TicketSystem.DTOs.Common
{
    /// <summary>The one JSON shape used for every error returned by the API.</summary>
    public class ErrorResponse
    {
        public int Status { get; set; }
        public string Message { get; set; } = string.Empty;
        public IDictionary<string, string[]>? Errors { get; set; }
        public string? TraceId { get; set; }
    }
}
