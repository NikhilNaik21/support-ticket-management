using System.ComponentModel.DataAnnotations;
using TicketSystem.Enums;
namespace TicketSystem.Models

{
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(256)]
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        public UserRole Role { get; set; }
        public List<Ticket> Tickets { get; set; } = new List<Ticket>();
    }
}
