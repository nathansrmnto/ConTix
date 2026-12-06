using ConTix.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Concert> Concerts => Set<Concert>();
    public DbSet<TicketCategory> TicketCategories => Set<TicketCategory>();
    public DbSet<Registration> Registrations => Set<Registration>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Concert>()
            .HasIndex(concert => new { concert.Status, concert.EventDateUtc });

        builder.Entity<TicketCategory>()
            .Property(category => category.Price)
            .HasPrecision(10, 2);
        builder.Entity<TicketCategory>()
            .ToTable(table => table.HasCheckConstraint(
                "CK_TicketCategories_Inventory",
                "[Price] > 0 AND [Capacity] >= 0 AND [AvailableQuantity] >= 0 AND [AvailableQuantity] <= [Capacity]"));
        builder.Entity<TicketCategory>()
            .HasOne(category => category.Concert)
            .WithMany(concert => concert.TicketCategories)
            .HasForeignKey(category => category.ConcertId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Registration>()
            .HasIndex(registration => registration.ConfirmationCode)
            .IsUnique();
        builder.Entity<Registration>()
            .ToTable(table => table.HasCheckConstraint(
                "CK_Registrations_Quantity",
                "[Quantity] >= 1 AND [Quantity] <= 10"));
        builder.Entity<Registration>()
            .HasOne(registration => registration.User)
            .WithMany()
            .HasForeignKey(registration => registration.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Registration>()
            .HasOne(registration => registration.TicketCategory)
            .WithMany(category => category.Registrations)
            .HasForeignKey(registration => registration.TicketCategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
