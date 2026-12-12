namespace ConTix.Infrastructure;

public static class AppPaths
{
    public static string ConTixDirectory
    {
        get
        {
            var overrideDirectory = Environment.GetEnvironmentVariable("CONTIX_DATA_DIRECTORY");
            if (!string.IsNullOrWhiteSpace(overrideDirectory))
            {
                return Path.GetFullPath(overrideDirectory);
            }

            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(localAppData, "ConTix");
        }
    }

    public static string LocalConfigPath => Path.Combine(ConTixDirectory, "appsettings.local.json");

    public static string LogDirectory => Path.Combine(ConTixDirectory, "logs");

    public static void EnsureLocalDirectory()
    {
        Directory.CreateDirectory(ConTixDirectory);
    }
}
