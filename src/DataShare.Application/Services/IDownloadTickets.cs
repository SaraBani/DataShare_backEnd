namespace DataShare.Application.Services;

/// <summary>Tickets de 5 minutes pour télécharger un fichier protégé par mot de passe.</summary>
public interface IDownloadTickets
{
    IssuedToken Issue(string linkToken);
    bool IsValid(string ticket, string linkToken);
}
