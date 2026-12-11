using System.ComponentModel.DataAnnotations;
using TicketSystem.Enums;

namespace TicketSystem.DTOs.Tickets
{
    public class UpdateTicketStatusRequest
    {
        [Required, EnumDataType(typeof(TicketStatus))]
        public TicketStatus? Status { get; set; }
    }
}
