using ConTix.Data;
using ConTix.Models;
using ConTix.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Configure ConnectionStrings:DefaultConnection with a local SQL Server connection string.");
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Events.OnRedirectToLogin = context =>
    {
        var requiresAdministrator = context.HttpContext.GetEndpoint()?
            .Metadata.GetOrderedMetadata<IAuthorizeData>()
            .Any(data => data.Roles?.Split(',').Any(role =>
                string.Equals(role.Trim(), "Administrator", StringComparison.Ordinal)) == true) == true;
        if (!requiresAdministrator)
        {
            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        }

        var returnUrl = $"{context.Request.PathBase}{context.Request.Path}{context.Request.QueryString}";
        var adminLoginUrl = QueryHelpers.AddQueryString(
            $"{context.Request.PathBase}/Admin/Login",
            options.ReturnUrlParameter,
            returnUrl);
        context.Response.Redirect(adminLoginUrl);
        return Task.CompletedTask;
    };
});
builder.Services.AddScoped<OrderService>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
    await SeedDemoConcertAsync(db);
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

await SeedRolesAndAdministratorAsync(app.Services, app.Configuration);

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Concerts}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

static async Task SeedRolesAndAdministratorAsync(IServiceProvider services, IConfiguration configuration)
{
    await using var scope = services.CreateAsyncScope();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var role in new[] { "Administrator", "Customer" })
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            var result = await roleManager.CreateAsync(new IdentityRole(role));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not create the {role} role: {string.Join("; ", result.Errors.Select(error => error.Description))}");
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
            "Configure both SeedAdmin:Email and SeedAdmin:Password to create a development administrator.");
    }

    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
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
                $"Could not create the configured administrator: {string.Join("; ", createResult.Errors.Select(error => error.Description))}");
        }
    }

    if (await userManager.IsInRoleAsync(admin, "Customer"))
    {
        throw new InvalidOperationException(
            "The configured administrator account is already a customer account. Use a separate administrator email.");
    }
    if (!await userManager.IsInRoleAsync(admin, "Administrator"))
    {
        var roleResult = await userManager.AddToRoleAsync(admin, "Administrator");
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not assign the Administrator role: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
        }
    }
}

static async Task SeedDemoConcertAsync(ApplicationDbContext db)
{
    if (await db.Concerts.AnyAsync())
    {
        return;
    }

    var now = DateTime.UtcNow;
    var concert = new Concert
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
    };

    db.Concerts.Add(concert);
    await db.SaveChangesAsync();
}
