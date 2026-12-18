using System.Threading.RateLimiting;
using DataShare.Api.Errors;

namespace DataShare.Api.Setup;

internal static class RateLimitSetup
{
    public const string Sensitive = "sensitive";

    /// <summary>10 essais par minute et par adresse IP, pour freiner ceux qui testent des mots de passe.</summary>
    public static void AddSensitiveRateLimit(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            // Derrière Nginx, il faudra activer ForwardedHeaders pour obtenir la vraie adresse IP.
            options.AddPolicy(Sensitive, http => RateLimitPartition.GetFixedWindowLimiter(
                $"{http.Request.Path}|{http.Connection.RemoteIpAddress}",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));

            options.OnRejected = async (context, ct) =>
                await ApiError.TooManyRequests.WriteAsync(context.HttpContext, ct);
        });
}
