using System.Diagnostics;

namespace DataShare.Api.Setup;

/// <summary>Écrit dans les logs, pour chaque requête : la route, le code, la durée et la taille des données.</summary>
internal static class RequestMetrics
{
    public const string Category = "DataShare.Metrics";

    public static void UseRequestMetrics(this WebApplication app)
    {
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger(Category);

        app.Use(async (http, next) =>
        {
            // Le modèle de la route (/links/{token}), jamais l'adresse réelle :
            // un lien de partage donne accès au fichier, il ne doit pas finir dans les logs.
            var route = (http.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "(route inconnue)";

            // La taille d'une réponse JSON n'est pas connue à l'avance : on compte les octets écrits.
            var body = http.Response.Body;
            var counter = new CountingStream(body);
            http.Response.Body = counter;
            var start = Stopwatch.GetTimestamp();
            try
            {
                await next(http);
            }
            finally
            {
                http.Response.Body = body;
                logger.LogInformation(
                    "{Method} /{Route} -> {StatusCode} en {ElapsedMs:0.0} ms, reçu {RequestBytes} octets, envoyé {ResponseBytes} octets",
                    http.Request.Method,
                    route,
                    http.Response.StatusCode,
                    Stopwatch.GetElapsedTime(start).TotalMilliseconds,
                    http.Request.ContentLength ?? 0,
                    counter.BytesWritten);
            }
        });
    }

    /// <summary>Laisse passer les octets vers la vraie réponse, en les comptant.</summary>
    private sealed class CountingStream(Stream inner) : Stream
    {
        public long BytesWritten { get; private set; }

        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override void Write(byte[] buffer, int offset, int count)
        {
            inner.Write(buffer, offset, count);
            BytesWritten += count;
        }

        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await inner.WriteAsync(buffer, cancellationToken);
            BytesWritten += buffer.Length;
        }

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override void Flush() => inner.Flush();
        public override Task FlushAsync(CancellationToken cancellationToken) => inner.FlushAsync(cancellationToken);
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }
}
