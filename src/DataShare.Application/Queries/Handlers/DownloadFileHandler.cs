namespace DataShare.Application.Queries.Handlers;

public sealed class DownloadFileHandler(
    IFileReader reader, IFileStorage storage, IDownloadTickets tickets, TimeProvider clock)
    : IQueryHandler<DownloadFileQuery, FileContent>
{
    public async Task<FileContent> HandleAsync(DownloadFileQuery query, CancellationToken ct)
    {
        var link = (await reader.FindLinkAsync(query.LinkToken, ct)).EnsureUsable(clock.GetUtcNow());

        var allowed = link.PasswordHash is null
            || (query.Ticket is not null && tickets.IsValid(query.Ticket, query.LinkToken));
        if (!allowed)
            throw new AppException(AppError.DownloadTicketRequired, "Saisissez le mot de passe du fichier.");

        return new FileContent(link.Name, link.Size, await storage.OpenAsync(link.StorageKey, ct));
    }
}
