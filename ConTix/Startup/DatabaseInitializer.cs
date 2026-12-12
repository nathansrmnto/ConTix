using ConTix.Data;
using ConTix.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ConTix.Startup;

public static class DatabaseInitializer
{
    public static async Task PrepareAsync(
        IServiceProvider services,
        IConfiguration configuration,
        bool autoMigrate,
        bool seedDemoData)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (autoMigrate)
        {
            await db.Database.MigrateAsync();
        }

        await SeedRolesAndAdministratorAsync(scope.ServiceProvider, configuration);
        if (seedDemoData)
        {
            await SeedDemoConcertAsync(db);
        }
    }

    private static async Task SeedRolesAndAdministratorAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { "Administrator", "Customer" })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create the {role} role: "
                        + string.Join("; ", result.Errors.Select(error => error.Description)));
                }
            }
        }

        var email = configuration["SeedAdmin:Email"];
        var password = configuration["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
        {
            return;
        }
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Configure both SeedAdmin:Email and SeedAdmin:Password to create an administrator.");
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = configuration["SeedAdmin:FullName"] ?? "ConTix Administrator",
                EmailConfirmed = true
            };
            var createResult = await userManager.CreateAsync(admin, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Could not create the configured administrator: "
                    + string.Join("; ", createResult.Errors.Select(error => error.Description)));
            }
        }

        if (await userManager.IsInRoleAsync(admin, "Customer"))
        {
            throw new InvalidOperationException(
                "The configured administrator account is already a customer account. "
                + "Use a separate administrator email.");
        }
        if (!await userManager.IsInRoleAsync(admin, "Administrator"))
        {
            var roleResult = await userManager.AddToRoleAsync(admin, "Administrator");
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Could not assign the Administrator role: "
                    + string.Join("; ", roleResult.Errors.Select(error => error.Description)));
            }
        }
    }

    private static async Task SeedDemoConcertAsync(ApplicationDbContext db)
    {
        if (await db.Concerts.AnyAsync())
        {
            return;
        }

        var now = DateTime.UtcNow;
        db.Concerts.Add(new Concert
        {
            Title = "The Midnight Signals — Live at Harborlight",
            Artist = "The Midnight Signals",
            Genre = "Indie Rock",
            Venue = "Harborlight Hall, Seattle",
            Description = "A sample concert for trying the ConTix ticket checkout flow.",
            EventDateUtc = now.AddDays(60),
            SalesOpenUtc = now,
            SalesCloseUtc = now.AddDays(59),
            Status = ConcertStatus.Upcoming,
            TicketCategories =
            [
                new TicketCategory
                {
                    Name = "General Admission",
                    Description = "Standard entry.",
                    Price = 45m,
                    Capacity = 50,
                    AvailableQuantity = 50
                },
                new TicketCategory
                {
                    Name = "VIP Experience",
                    Description = "Premium entry near the stage with priority admission.",
                    Price = 150m,
                    Capacity = 10,
                    AvailableQuantity = 10
                },
                new TicketCategory
                {
                    Name = "Balcony",
                    Description = "Balcony-level entry with an elevated view.",
                    Price = 85m,
                    Capacity = 25,
                    AvailableQuantity = 25
                }
            ]
        });
        await db.SaveChangesAsync();
    }
}
