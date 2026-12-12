using ConTix.Infrastructure;
using Microsoft.Extensions.Configuration;

namespace ConTix.Tests;

[TestFixture]
public sealed class StartupHelpersTests
{
    [Test]
    public void CliOptionsParseRecognizesMigrateOnly()
    {
        var options = CliOptions.Parse(["--migrate-only"]);

        Assert.That(options.MigrateOnly, Is.True);
        Assert.That(options.ShowHelp, Is.False);
    }

    [Test]
    public void CliOptionsParseRejectsUnknownArguments()
    {
        Assert.Throws<ArgumentException>(() => CliOptions.Parse(["--unknown"]));
    }

    [Test]
    public async Task RetryPolicyRetriesOnlyRetryableFailures()
    {
        var attempts = 0;
        await RetryPolicy.ExecuteAsync(
            () =>
            {
                attempts++;
                if (attempts < 3)
                {
                    throw new InvalidOperationException("temporary");
                }

                return Task.CompletedTask;
            },
            maxAttempts: 5,
            delayFactory: _ => TimeSpan.Zero,
            shouldRetry: exception => exception is InvalidOperationException);

        Assert.That(attempts, Is.EqualTo(3));
    }

    [Test]
    public void RetryPolicyDoesNotRetryNonRetryableFailures()
    {
        var attempts = 0;
        Assert.ThrowsAsync<InvalidOperationException>(() => RetryPolicy.ExecuteAsync(
            () =>
            {
                attempts++;
                throw new InvalidOperationException("permanent");
            },
            maxAttempts: 5,
            delayFactory: _ => TimeSpan.Zero,
            shouldRetry: _ => false));

        Assert.That(attempts, Is.EqualTo(1));
    }

    [Test]
    public void ConnectionStringRedactorReturnsOnlyServerAndDatabase()
    {
        var target = ConnectionStringRedactor.GetServerDatabase(
            "Server=localhost;Database=ConTix;User ID=test;Password=secret;");

        Assert.Multiple(() =>
        {
            Assert.That(target.Server, Is.EqualTo("localhost"));
            Assert.That(target.Database, Is.EqualTo("ConTix"));
            Assert.That(target.ToString(), Does.Not.Contain("secret"));
            Assert.That(target.ToString(), Does.Not.Contain("test"));
        });
    }

    [Test]
    public void AppVersionRemovesBuildMetadata()
    {
        Assert.That(AppVersion.GetDisplayVersion("1.2.3+abc123"), Is.EqualTo("1.2.3"));
    }

    [Test]
    public void EndpointConfigurationRecognizesHttpsOnly()
    {
        var localConfiguration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ASPNETCORE_URLS"] = "http://127.0.0.1:5000"
            })
            .Build();
        var httpsConfiguration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ASPNETCORE_URLS"] = "https://localhost:5001"
            })
            .Build();

        Assert.Multiple(() =>
        {
            Assert.That(EndpointConfiguration.HasHttpsEndpoint(localConfiguration), Is.False);
            Assert.That(EndpointConfiguration.HasHttpsEndpoint(httpsConfiguration), Is.True);
        });
    }
}
