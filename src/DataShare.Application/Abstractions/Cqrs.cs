namespace DataShare.Application.Abstractions;

// CQRS : on sépare ce qui AGIT (commandes) de ce qui LIT (requêtes).

/// <summary>Une action : créer, supprimer, se connecter…</summary>
public interface ICommand<TResult>;

/// <summary>Une lecture. Ne modifie jamais les données.</summary>
public interface IQuery<TResult>;

public interface ICommandHandler<in TCommand, TResult> where TCommand : ICommand<TResult>
{
    Task<TResult> HandleAsync(TCommand command, CancellationToken ct);
}

public interface IQueryHandler<in TQuery, TResult> where TQuery : IQuery<TResult>
{
    Task<TResult> HandleAsync(TQuery query, CancellationToken ct);
}

/// <summary>Résultat d'une commande qui n'a rien à renvoyer.</summary>
public readonly record struct Nothing;
