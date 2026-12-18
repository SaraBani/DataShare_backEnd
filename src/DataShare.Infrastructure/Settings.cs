using Microsoft.Extensions.Configuration;

namespace DataShare.Infrastructure;

internal static class Settings
{
    /// <summary>Lit un réglage obligatoire, avec une erreur claire s'il manque.</summary>
    public static string Require(this IConfiguration config, string name) =>
        config[name] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException(
                $"Réglage manquant : {name}. Lancez « dotnet run setup.cs » pour créer le fichier .env.");
}
