using ConTix.Controllers;
using ConTix.Data;
using ConTix.Models;
using ConTix.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Mvc;

namespace ConTix.Tests;

[TestFixture]
public sealed class AdminCustomerBlockTests
{
    private SqliteConnection connection = null!;
    private ServiceProvider services = null!;
    private ApplicationDbContext db = null!;
    private UserManager<ApplicationUser> userManager = null!;

    [SetUp]
    public async Task SetUpAsync()
    {
        connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddLogging();
        serviceCollection.AddDbContext<ApplicationDbContext>(
            options => options.UseSqlite(connection));
        serviceCollection
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        services = serviceCollection.BuildServiceProvider();
        db = services.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();
        userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        await userManager.CreateAsync(new ApplicationUser
        {
            Id = "customer-1",
            UserName = "customer@example.test",
            Email = "customer@example.test",
            FullName = "Test Customer"
        });
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        await roleManager.CreateAsync(new IdentityRole("Customer"));
        var customer = await userManager.FindByIdAsync("customer-1");
        Assert.That(customer, Is.Not.Null);
        await userManager.AddToRoleAsync(
            customer!,
            "Customer");
    }

    [TearDown]
    public async Task TearDownAsync()
    {
        userManager.Dispose();
        await db.DisposeAsync();
        await services.DisposeAsync();
        await connection.DisposeAsync();
    }

    [Test]
    public async Task BlockingCustomerPersistsLockoutState()
    {
        var controller = CreateController();

        await controller.SetCustomerBlocked("customer-1", blocked: true);

        db.ChangeTracker.Clear();
        var customer = await userManager.FindByIdAsync("customer-1");
        Assert.Multiple(() =>
        {
            Assert.That(customer, Is.Not.Null);
            Assert.That(customer!.LockoutEnabled, Is.True);
            Assert.That(customer.LockoutEnd, Is.Not.Null);
            Assert.That(customer.LockoutEnd > DateTimeOffset.UtcNow, Is.True);
        });

        var customersResult = await controller.Customers(null);
        var view = customersResult as ViewResult;
        var model = view?.Model as IReadOnlyList<AdminCustomerViewModel>;
        Assert.That(model?.Single().IsBlocked, Is.True);
    }

    [Test]
    public async Task UnblockingCustomerClearsLockoutState()
    {
        var controller = CreateController();
        await controller.SetCustomerBlocked("customer-1", blocked: true);

        await controller.SetCustomerBlocked("customer-1", blocked: false);

        db.ChangeTracker.Clear();
        var customer = await userManager.FindByIdAsync("customer-1");
        Assert.Multiple(() =>
        {
            Assert.That(customer, Is.Not.Null);
            Assert.That(customer!.LockoutEnabled, Is.True);
            Assert.That(customer.LockoutEnd, Is.Null);
            Assert.That(customer.AccessFailedCount, Is.Zero);
        });

        var customersResult = await controller.Customers(null);
        var view = customersResult as ViewResult;
        var model = view?.Model as IReadOnlyList<AdminCustomerViewModel>;
        Assert.That(model?.Single().IsBlocked, Is.False);
    }

    private AdminController CreateController()
    {
        var controller = new AdminController(
            db,
            userManager,
            NullLogger<AdminController>.Instance);
        controller.TempData = new TempDataDictionary(
            new DefaultHttpContext(),
            new TestTempDataProvider());
        return controller;
    }

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        private IDictionary<string, object> values = new Dictionary<string, object>();

        public IDictionary<string, object> LoadTempData(HttpContext context) => values;

        public void SaveTempData(
            HttpContext context,
            IDictionary<string, object> values) => this.values = values;
    }
}
