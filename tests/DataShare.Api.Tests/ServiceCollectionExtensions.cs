using Microsoft.Extensions.DependencyInjection;

namespace DataShare.Api.Tests;

internal static class ServiceCollectionExtensions
{
    /// <summary>Retire tous les services enregistrés pour ce type.</summary>
    public static void RemoveAll<T>(this IServiceCollection services)
    {
        foreach (var service in services.Where(s => s.ServiceType == typeof(T)).ToList())
            services.Remove(service);
    }
}
