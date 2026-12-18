namespace DataShare.Application.Queries.Handlers;

public sealed class GetLinkHandler(IFileReader reader, TimeProvider clock) : IQueryHandler<GetLinkQuery, LinkDetails>
{
    public async Task<LinkDetails> HandleAsync(GetLinkQuery query, CancellationToken ct)
    {
        var link = (await reader.FindLinkAsync(query.LinkToken, ct)).EnsureUsable(clock.GetUtcNow());
        return new LinkDetails(link.Name, link.MimeType, link.Size, link.ExpiresAt, link.PasswordHash is not null);
    }
}
