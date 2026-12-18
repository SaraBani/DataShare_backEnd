namespace DataShare.Application.Services;

internal static class LinkChecks
{
    /// <summary>Un lien inconnu ou expiré donne une erreur claire (US02).</summary>
    public static LinkTarget EnsureUsable(this LinkTarget? link, DateTimeOffset now)
    {
        if (link is null)
            throw new AppException(AppError.LinkNotFound, "Ce lien est invalide ou n'existe plus.");
        if (link.ExpiresAt <= now)
            throw new AppException(AppError.LinkExpired, "Ce lien a expiré.");
        return link;
    }
}
