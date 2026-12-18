namespace DataShare.Api.Setup;

internal static class DotEnv
{
    /// <summary>Lit le fichier .env du projet (le même que Docker). Les variables du système restent prioritaires.</summary>
    public static void AddDotEnv(this ConfigurationManager config)
    {
        for (var folder = new DirectoryInfo(Directory.GetCurrentDirectory()); folder is not null; folder = folder.Parent)
        {
            var path = Path.Combine(folder.FullName, ".env");
            if (!File.Exists(path)) continue;

            var values = File.ReadLines(path)
                .Select(line => line.Trim())
                .Where(line => line.Length > 0 && !line.StartsWith('#') && line.Contains('='))
                .Select(line => line.Split('=', 2))
                .Where(parts => Environment.GetEnvironmentVariable(parts[0].Trim()) is null)
                .ToDictionary(parts => parts[0].Trim(), parts => (string?)parts[1].Trim());
            config.AddInMemoryCollection(values);
            return;
        }
    }
}
