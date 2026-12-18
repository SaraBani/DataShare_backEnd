namespace DataShare.Application.Queries;

/// <summary>US02 : télécharger le fichier.</summary>
public sealed record DownloadFileQuery(string LinkToken, string? Ticket) : IQuery<FileContent>;
