using Amazon.Runtime;
using Amazon.S3;
using DataShare.Application.Abstractions;
using DataShare.Application.Commands;
using DataShare.Application.Commands.Handlers;
using DataShare.Application.DTOs;
using DataShare.Application.Exceptions;
using DataShare.Application.Queries;
using DataShare.Application.Queries.Handlers;
using DataShare.Application.Services;
using DataShare.Infrastructure.Database;
using DataShare.Infrastructure.Purge;
using DataShare.Infrastructure.Security;
using DataShare.Infrastructure.Storage;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DataShare.Infrastructure;

/// <summary>Branche les vrais outils (PostgreSQL, Garage, JWT) sur les interfaces de l'Application.</summary>
public static class InfrastructureSetup
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        AddDatabase(services, config);
        AddStorage(services, config);
        AddSecurity(services, config);
        services.AddHostedService<DailyPurge>();
        return services;
    }

    private static void AddDatabase(IServiceCollection services, IConfiguration config)
    {
        var connection = new NpgsqlConnectionStringBuilder
        {
            Host = config["POSTGRES_HOST"] ?? "localhost",
            Port = int.Parse(config["POSTGRES_PORT"] ?? "5432"),
            Database = config.Require("POSTGRES_DB"),
            Username = config.Require("POSTGRES_USER"),
            Password = config.Require("POSTGRES_PASSWORD"),
        }.ConnectionString;

        services.AddDbContext<DataShareDbContext>(options => options.UseNpgsql(connection));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IFileRepository, FileRepository>();
        services.AddScoped<IFileReader, FileReader>();
    }

    private static void AddStorage(IServiceCollection services, IConfiguration config)
    {
        services.AddSingleton<IAmazonS3>(new AmazonS3Client(
            new BasicAWSCredentials(config.Require("S3_ACCESS_KEY"), config.Require("S3_SECRET_KEY")),
            new AmazonS3Config
            {
                ServiceURL = config.Require("S3_ENDPOINT"),
                AuthenticationRegion = config.Require("S3_REGION"), // la même que dans garage.toml
                ForcePathStyle = true, // adresse du type http://hote/bucket/fichier
                // Contrôles propres à AWS, inutiles avec Garage
                RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
            }));
        services.AddSingleton<S3FileStorage>();
        services.AddSingleton<IFileStorage>(provider => provider.GetRequiredService<S3FileStorage>());
    }

    private static void AddSecurity(IServiceCollection services, IConfiguration config)
    {
        services.AddDataProtection();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<IAccessTokenIssuer, JwtIssuer>();
        services.AddSingleton<IDownloadTickets, DownloadTickets>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false; // garder le nom « sub » tel quel
            options.TokenValidationParameters = JwtIssuer.Validation(config);
        });
    }
}
