using DataShare.Application.Abstractions;
using DataShare.Application.Commands;
using DataShare.Application.Commands.Handlers;
using DataShare.Application.DTOs;
using DataShare.Application.Exceptions;
using DataShare.Application.Queries;
using DataShare.Application.Queries.Handlers;
using DataShare.Application.Services;

namespace DataShare.Api.Setup;

internal static class ApplicationSetup
{
    /// <summary>La liste de tout ce que l'application sait faire.</summary>
    public static void AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);

        // Commandes (agir)
        services.AddScoped<ICommandHandler<RegisterUserCommand, UserDetails>, RegisterUserHandler>();
        services.AddScoped<ICommandHandler<LoginUserCommand, LoginResult>, LoginUserHandler>();
        services.AddScoped<ICommandHandler<UploadFileCommand, FileDetails>, UploadFileHandler>();
        services.AddScoped<ICommandHandler<DeleteFileCommand, Nothing>, DeleteFileHandler>();
        services.AddScoped<ICommandHandler<PurgeExpiredFilesCommand, PurgeResult>, PurgeExpiredFilesHandler>();
        services.AddScoped<ICommandHandler<UnlockLinkCommand, IssuedToken>, UnlockLinkHandler>();

        // Requêtes (lire)
        services.AddScoped<IQueryHandler<ListMyFilesQuery, IReadOnlyList<FileDetails>>, ListMyFilesHandler>();
        services.AddScoped<IQueryHandler<GetLinkQuery, LinkDetails>, GetLinkHandler>();
        services.AddScoped<IQueryHandler<DownloadFileQuery, FileContent>, DownloadFileHandler>();
    }
}
