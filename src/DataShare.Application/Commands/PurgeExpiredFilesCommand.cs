namespace DataShare.Application.Commands;

/// <summary>US10 : effacer les fichiers expirés. Lancée chaque jour.</summary>
public sealed record PurgeExpiredFilesCommand : ICommand<PurgeResult>;
