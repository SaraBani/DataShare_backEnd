using DataShare.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Xunit;

namespace DataShare.Infrastructure.Tests.Security;

public sealed class DownloadTicketsTests
{
    private readonly DownloadTickets _tickets = new(new EphemeralDataProtectionProvider());

    [Fact]
    public void Un_ticket_dure_5_minutes_et_marche_pour_son_lien()
    {
        var ticket = _tickets.Issue("lien-a");

        Assert.Equal(300, ticket.ExpiresInSeconds);
        Assert.True(_tickets.IsValid(ticket.Value, "lien-a"));
    }

    [Fact]
    public void Un_ticket_ne_marche_pas_pour_un_autre_lien() =>
        Assert.False(_tickets.IsValid(_tickets.Issue("lien-a").Value, "lien-b"));

    [Fact]
    public void Un_ticket_invente_est_refuse() =>
        Assert.False(_tickets.IsValid("n-importe-quoi", "lien-a"));
}
