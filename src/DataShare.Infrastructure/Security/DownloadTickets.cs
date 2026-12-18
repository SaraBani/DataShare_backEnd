using System.Security.Cryptography;
using DataShare.Application.Abstractions;
using DataShare.Application.Commands;
using DataShare.Application.Commands.Handlers;
using DataShare.Application.DTOs;
using DataShare.Application.Exceptions;
using DataShare.Application.Queries;
using DataShare.Application.Queries.Handlers;
using DataShare.Application.Services;
using Microsoft.AspNetCore.DataProtection;

namespace DataShare.Infrastructure.Security;


internal sealed class DownloadTickets(IDataProtectionProvider protection) : IDownloadTickets
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private readonly ITimeLimitedDataProtector _protector =
        protection.CreateProtector("DataShare.DownloadTicket").ToTimeLimitedDataProtector();

    public IssuedToken Issue(string linkToken) =>
        new(_protector.Protect(linkToken, Lifetime), (int)Lifetime.TotalSeconds);

    public bool IsValid(string ticket, string linkToken)
    {
        try
        {
            // Un ticket ne sert que pour le lien pour lequel il a été créé.
            return _protector.Unprotect(ticket) == linkToken;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}
