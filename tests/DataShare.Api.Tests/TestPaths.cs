namespace DataShare.Api.Tests;

internal static class TestPaths
{
    /// <summary>Le dossier qui contient DataShare.sln, pour retrouver init.sql.</summary>
    public static string Root { get; } = FindRoot();

    private static string FindRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "DataShare.sln")))
            folder = folder.Parent;
        return folder?.FullName ?? throw new InvalidOperationException("DataShare.sln introuvable.");
    }
}
