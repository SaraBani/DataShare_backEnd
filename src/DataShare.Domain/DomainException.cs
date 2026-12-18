namespace DataShare.Domain;

public enum DomainError
{
    InvalidValue,
    FileTooLarge,
    FileTypeForbidden,
}

/// <summary>Une règle métier n'est pas respectée.</summary>
public sealed class DomainException(DomainError error, string field, string message) : Exception(message)
{
    public DomainError Error { get; } = error;

    /// <summary>Champ concerné, pour que le front affiche l'erreur au bon endroit.</summary>
    public string Field { get; } = field;
}
