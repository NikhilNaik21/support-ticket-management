using Microsoft.EntityFrameworkCore;
using TicketSystem.Models;

namespace TicketSystem.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        public DbSet<User> Users { get; set; }
        public DbSet<Ticket> Tickets { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>(user =>
            {
                user.HasIndex(u => u.Email).IsUnique();
                user.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
            });

            modelBuilder.Entity<Ticket>(ticket =>
            {
                ticket.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
                ticket.HasOne(t => t.CreatedBy)
                      .WithMany(u => u.Tickets)
                      .HasForeignKey(t => t.CreatedById)
                      .OnDelete(DeleteBehavior.Restrict);
            });
        }

    }
}
