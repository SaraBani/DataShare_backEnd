namespace DataShare.Application.Queries;

/// <summary>US02 : voir le nom et la taille du fichier avant de le télécharger.</summary>
public sealed record GetLinkQuery(string LinkToken) : IQuery<LinkDetails>;
