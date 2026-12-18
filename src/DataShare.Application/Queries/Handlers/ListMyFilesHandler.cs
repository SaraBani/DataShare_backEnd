namespace DataShare.Application.Queries.Handlers;

public sealed class ListMyFilesHandler(IFileReader reader, TimeProvider clock)
    : IQueryHandler<ListMyFilesQuery, IReadOnlyList<FileDetails>>
{
    public Task<IReadOnlyList<FileDetails>> HandleAsync(ListMyFilesQuery query, CancellationToken ct) =>
        reader.ListOwnedAsync(query.OwnerId, query.Status, query.Tag, clock.GetUtcNow(), ct);
}
