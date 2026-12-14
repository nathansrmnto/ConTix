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
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Concert>()
            .HasIndex(concert => new { concert.Status, concert.EventDateUtc });
        builder.Entity<Concert>()
            .ToTable(table => table.HasCheckConstraint(
                "CK_Concerts_SalesWindow",
                "[SalesOpenUtc] < [SalesCloseUtc] AND [SalesCloseUtc] < [EventDateUtc]"));

        builder.Entity<TicketCategory>()
            .Property(category => category.Price)
            .HasPrecision(10, 2);
        var categoryVersion = builder.Entity<TicketCategory>()
            .Property(category => category.RowVersion);
        if (Database.IsSqlServer())
        {
            categoryVersion.IsRowVersion();
        }
        else
        {
            categoryVersion.IsConcurrencyToken();
        }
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

        builder.Entity<CartItem>()
            .HasIndex(item => new { item.UserId, item.TicketCategoryId })
            .IsUnique();
        builder.Entity<CartItem>()
            .ToTable(table => table.HasCheckConstraint(
                "CK_CartItems_Quantity",
                "[Quantity] >= 1 AND [Quantity] <= 10"));
        builder.Entity<CartItem>()
            .HasOne(item => item.TicketCategory)
            .WithMany()
            .HasForeignKey(item => item.TicketCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Order>()
            .HasIndex(order => order.Reference)
            .IsUnique();
        builder.Entity<Order>()
            .Property(order => order.Total)
            .HasPrecision(12, 2);
        builder.Entity<Order>()
            .Property(order => order.Subtotal)
            .HasPrecision(12, 2);
        builder.Entity<Order>()
            .Property(order => order.ServiceFee)
            .HasPrecision(12, 2);
        builder.Entity<Order>()
            .Property(order => order.Tax)
            .HasPrecision(12, 2);
        builder.Entity<Order>()
            .Property(order => order.Discount)
            .HasPrecision(12, 2);
        builder.Entity<Order>()
            .HasIndex(order => order.IdempotencyKey)
            .IsUnique();
        var orderVersion = builder.Entity<Order>()
            .Property(order => order.RowVersion);
        if (Database.IsSqlServer())
        {
            orderVersion.IsRowVersion();
        }
        else
        {
            orderVersion.IsConcurrencyToken();
        }
        builder.Entity<Order>()
            .ToTable(table => table.HasCheckConstraint("CK_Orders_Total", "[Total] > 0"));
        builder.Entity<Order>()
            .HasOne(order => order.User)
            .WithMany()
            .HasForeignKey(order => order.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<OrderItem>()
            .Property(item => item.UnitPrice)
            .HasPrecision(12, 2);
        builder.Entity<OrderItem>()
            .ToTable(table => table.HasCheckConstraint(
                "CK_OrderItems_QuantityAndPrice",
                "[Quantity] >= 1 AND [UnitPrice] > 0"));
        builder.Entity<OrderItem>()
            .HasOne(item => item.TicketCategory)
            .WithMany()
            .HasForeignKey(item => item.TicketCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Payment>()
            .Property(payment => payment.Amount)
            .HasPrecision(12, 2);
        builder.Entity<Payment>()
            .HasIndex(payment => payment.IdempotencyKey)
            .IsUnique();
        builder.Entity<Payment>()
            .ToTable(table => table.HasCheckConstraint("CK_Payments_Amount", "[Amount] > 0"));
        builder.Entity<Payment>()
            .HasOne(payment => payment.Order)
            .WithMany(order => order.Payments)
            .HasForeignKey(payment => payment.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<OrderStatusHistory>()
            .HasOne(history => history.Order)
            .WithMany(order => order.StatusHistory)
            .HasForeignKey(history => history.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Ticket>()
            .HasIndex(ticket => ticket.Code)
            .IsUnique();
        builder.Entity<Ticket>()
            .HasOne(ticket => ticket.OrderItem)
            .WithMany(item => item.Tickets)
            .HasForeignKey(ticket => ticket.OrderItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<OutboxMessage>()
            .HasIndex(message => message.CreatedAtUtc);
    }
}
