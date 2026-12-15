using ConTix.Data;
using ConTix.Infrastructure;
using ConTix.Models;
using ConTix.Services;
using ConTix.Startup;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var exitCode = await RunAsync(args);
Environment.ExitCode = exitCode;

static async Task<int> RunAsync(string[] args)
{
    CliOptions cliOptions;
    try
    {
        cliOptions = CliOptions.Parse(args);
    }
    catch (ArgumentException exception)
    {
        Console.Error.WriteLine(exception.Message);
        Console.Error.WriteLine("Usage: ConTix.exe [--migrate-only]");
        return 1;
    }

    if (cliOptions.ShowHelp)
    {
        Console.WriteLine("ConTix.exe [--migrate-only]");
        Console.WriteLine("--migrate-only  Apply migrations and seed configured roles/admin, then exit.");
        return 0;
    }

    var builder = WebApplication.CreateBuilder(args);
    AppPaths.EnsureLocalDirectory();

    builder.Configuration.AddJsonFile(
        new PhysicalFileProvider(AppPaths.ConTixDirectory),
        Path.GetFileName(AppPaths.LocalConfigPath),
        optional: true,
        reloadOnChange: false);
    builder.Configuration.AddEnvironmentVariables();
    builder.Configuration.AddCommandLine(args);

    builder.Configuration["App:Version"] = AppVersion.GetVersion();
    builder.Logging.AddProvider(new FileLoggerProvider(AppPaths.LogDirectory));

    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        Console.Error.WriteLine(
            "ConTix requires ConnectionStrings:DefaultConnection. "
            + "Run Install-ConTix.ps1 or set the connection string in appsettings.local.json.");
        return 1;
    }

    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(connectionString, sqlOptions => sqlOptions.EnableRetryOnFailure()));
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
    builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    {
        options.ValidationInterval = TimeSpan.Zero;
    });
    builder.Services.AddScoped<OrderService>();
    builder.Services.AddScoped<CheckoutService>();
    builder.Services.AddScoped<IPaymentGateway, SimulatedPaymentGateway>();
    builder.Services.AddScoped<IEmailSender, OutboxEmailSender>();
    builder.Services.AddScoped<QrCodeService>();
    builder.Services.AddScoped<TicketPdfService>();
    builder.Services.AddScoped<CalendarService>();
    builder.Services.AddScoped<TicketService>();
    builder.Services.AddHostedService<HoldExpiryHostedService>();
    builder.Services.AddControllersWithViews();

    var listeningUrls = builder.Configuration["ASPNETCORE_URLS"]
        ?? builder.Configuration["Urls"]
        ?? "http://127.0.0.1:5000";
    builder.WebHost.UseUrls(listeningUrls);

    var app = builder.Build();
    var autoMigrate = cliOptions.MigrateOnly
        || builder.Configuration.GetValue("Database:AutoMigrate", true);
    var seedDemoData = app.Environment.IsDevelopment()
        || builder.Configuration.GetValue("Seed:DemoData", false);

    try
    {
        app.Logger.LogInformation("ConTix {Version} starting", AppVersion.GetVersion());

        await RetryPolicy.ExecuteAsync(
            () => DatabaseInitializer.PrepareAsync(
                app.Services,
                app.Configuration,
                autoMigrate,
                seedDemoData),
            maxAttempts: 5,
            delayFactory: RetryPolicy.StartupDelay,
            shouldRetry: StartupErrorReporter.IsDatabaseSetupFailure,
            onRetry: (exception, attempt) =>
                app.Logger.LogWarning(
                    "Database startup attempt {Attempt} failed. Retrying. Error={Error}",
                    attempt,
                    exception.Message));

        if (cliOptions.MigrateOnly)
        {
            app.Logger.LogInformation("Database migration completed successfully");
            Console.WriteLine("Database migration completed successfully.");
            return 0;
        }

        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseExceptionHandler("/Home/Error");
            app.UseHsts();
        }

        if (EndpointConfiguration.HasHttpsEndpoint(app.Configuration))
        {
            app.UseHttpsRedirection();
        }
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapGet("/healthz", async (ApplicationDbContext db, CancellationToken cancellationToken) =>
        {
            var reachable = await db.Database.CanConnectAsync(cancellationToken);
            return reachable
                ? Results.Ok(new { status = "ok" })
                : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        });
        app.MapStaticAssets();
        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Concerts}/{action=Index}/{id?}")
            .WithStaticAssets();

        await app.RunAsync();
        return 0;
    }
    catch (Exception exception)
    {
        StartupErrorReporter.Report(exception, app.Configuration, app.Logger);
        return 1;
    }
}
