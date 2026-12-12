using System.Data.Common;
using System.Reflection;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace ConTix.Infrastructure;

public sealed record CliOptions(bool MigrateOnly, bool ShowHelp)
{
    public static CliOptions Parse(IEnumerable<string> arguments)
    {
        var values = arguments.ToArray();
        var migrateOnly = values.Contains("--migrate-only", StringComparer.OrdinalIgnoreCase);
        var showHelp = values.Contains("--help", StringComparer.OrdinalIgnoreCase)
            || values.Contains("-h", StringComparer.OrdinalIgnoreCase);

        var unknown = values.Where(value =>
            !string.Equals(value, "--migrate-only", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(value, "--help", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(value, "-h", StringComparison.OrdinalIgnoreCase)).ToArray();
        if (unknown.Length > 0)
        {
            throw new ArgumentException($"Unknown argument: {unknown[0]}");
        }

        return new CliOptions(migrateOnly, showHelp);
    }
}

public static class RetryPolicy
{
    public static async Task ExecuteAsync(
        Func<Task> operation,
        int maxAttempts,
        Func<int, TimeSpan> delayFactory,
        Func<Exception, bool> shouldRetry,
        Action<Exception, int>? onRetry = null)
    {
        if (maxAttempts < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxAttempts));
        }

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                await operation();
                return;
            }
            catch (Exception exception) when (attempt < maxAttempts && shouldRetry(exception))
            {
                onRetry?.Invoke(exception, attempt);
                await Task.Delay(delayFactory(attempt));
            }
        }
    }

    public static TimeSpan StartupDelay(int failedAttempt)
    {
        return TimeSpan.FromSeconds(Math.Pow(2, failedAttempt - 1));
    }
}

public static class AppVersion
{
    public static string GetVersion()
    {
        return GetVersion(Assembly.GetEntryAssembly());
    }

    public static string GetVersion(Assembly? assembly)
    {
        var informationalVersion = assembly?
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;
        return GetDisplayVersion(informationalVersion ?? "0.0.0");
    }

    public static string GetDisplayVersion(string version)
    {
        var buildSeparator = version.IndexOf('+');
        return buildSeparator < 0 ? version : version[..buildSeparator];
    }
}

public static class EndpointConfiguration
{
    public static bool HasHttpsEndpoint(IConfiguration configuration)
    {
        if (!string.IsNullOrWhiteSpace(configuration["ASPNETCORE_HTTPS_PORT"])
            || !string.IsNullOrWhiteSpace(configuration["HTTPS_PORT"]))
        {
            return true;
        }

        var urls = new[]
        {
            configuration["ASPNETCORE_URLS"],
            configuration["Urls"],
            configuration["Kestrel:Endpoints:Https:Url"]
        };
        return urls.Where(value => !string.IsNullOrWhiteSpace(value))
            .SelectMany(value => value!.Split(';'))
            .Any(value => value.TrimStart().StartsWith("https://", StringComparison.OrdinalIgnoreCase));
    }
}

public sealed record ServerDatabase(string Server, string Database);

public static class ConnectionStringRedactor
{
    public static ServerDatabase GetServerDatabase(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return new ServerDatabase("configured server", "configured database");
        }

        try
        {
            var builder = new SqlConnectionStringBuilder(connectionString);
            return new ServerDatabase(
                string.IsNullOrWhiteSpace(builder.DataSource) ? "configured server" : builder.DataSource,
                string.IsNullOrWhiteSpace(builder.InitialCatalog) ? "configured database" : builder.InitialCatalog);
        }
        catch (ArgumentException)
        {
            return new ServerDatabase("configured server", "configured database");
        }
    }
}

public static class StartupErrorReporter
{
    public static bool IsDatabaseSetupFailure(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is DbException)
            {
                return true;
            }
        }

        return false;
    }

    public static void Report(Exception exception, IConfiguration configuration, ILogger? logger)
    {
        if (IsDatabaseSetupFailure(exception))
        {
            var target = ConnectionStringRedactor.GetServerDatabase(
                configuration.GetConnectionString("DefaultConnection"));
            var sqlException = FindSqlException(exception);
            var errorNumber = sqlException?.Number;
            var errorDetail = errorNumber.HasValue
                ? $" SQL error {errorNumber.Value}: {sqlException?.Message}"
                : $" {exception.Message}";

            logger?.LogError(
                "ConTix database startup failed. Server={Server} Database={Database} Error={Error}",
                target.Server,
                target.Database,
                errorDetail);
            Console.Error.WriteLine(
                $"ConTix could not prepare the database on server '{target.Server}' "
                + $"and database '{target.Database}'.{errorDetail}");
            Console.Error.WriteLine("Likely fixes:");
            Console.Error.WriteLine("  1. Run Install-ConTix.ps1 -Repair.");
            Console.Error.WriteLine("  2. Start LocalDB with: sqllocaldb start MSSQLLocalDB");
            Console.Error.WriteLine("  3. Check ConnectionStrings:DefaultConnection in appsettings.local.json.");
            Console.Error.WriteLine("See %LOCALAPPDATA%\\ConTix\\logs for details.");
            return;
        }

        logger?.LogError(exception, "ConTix startup failed.");
        Console.Error.WriteLine($"ConTix failed to start: {exception.Message}");
        Console.Error.WriteLine("See %LOCALAPPDATA%\\ConTix\\logs for details.");
    }

    private static SqlException? FindSqlException(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException sqlException)
            {
                return sqlException;
            }
        }

        return null;
    }
}
