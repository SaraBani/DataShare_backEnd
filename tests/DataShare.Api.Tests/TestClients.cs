using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DataShare.Api.Tests;

/// <summary>
/// L'API limite les essais par adresse IP. En test, toutes les demandes arrivent sans adresse :
/// chaque client reçoit donc la sienne, pour que les tests ne se bloquent pas entre eux.
/// </summary>
public static class TestClients
{
    private const string IpHeader = "X-Test-Ip";
    private static int _lastIp;

    /// <summary>Un client HTTP avec sa propre adresse IP.</summary>
    public static HttpClient NewClient(this WebApplicationFactory<Program> api)
    {
        var client = api.CreateClient();
        var number = Interlocked.Increment(ref _lastIp);
        client.DefaultRequestHeaders.Add(IpHeader, $"10.0.{number / 250}.{number % 250 + 1}");
        return client;
    }

    /// <summary>Place l'adresse du client sur la connexion, avant tout le reste de l'API.</summary>
    internal sealed class IpStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((http, nextMiddleware) =>
            {
                if (IPAddress.TryParse(http.Request.Headers[IpHeader], out var ip))
                    http.Connection.RemoteIpAddress = ip;
                return nextMiddleware(http);
            });
            next(app);
        };
    }
}
