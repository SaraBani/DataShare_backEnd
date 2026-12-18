namespace DataShare.Application.Commands;

/// <summary>US06 : supprimer un de ses fichiers.</summary>
public sealed record DeleteFileCommand(Guid FileId, Guid OwnerId) : ICommand<Nothing>;
