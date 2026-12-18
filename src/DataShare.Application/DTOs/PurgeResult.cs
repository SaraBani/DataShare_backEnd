namespace DataShare.Application.DTOs;

public sealed record PurgeResult(int Deleted, IReadOnlyList<PurgeFailure> Failures);

public sealed record PurgeFailure(Guid FileId, Exception Error);
