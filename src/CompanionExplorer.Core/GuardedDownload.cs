namespace CompanionExplorer.Core;

/// <summary>
/// Descarga por HTTPS siguiendo redirects a mano. Cada salto tiene que pasar el predicado.
/// </summary>
public static class GuardedDownload
{
    public static async Task DownloadAsync(
        HttpClient http,
        Uri url,
        string destination,
        long maxBytes,
        Func<Uri, bool> allow,
        CancellationToken cancellationToken)
    {
        if (maxBytes <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxBytes));

        var current = url;
        for (var hop = 0; hop < 5; hop++)
        {
            if (!allow(current))
                throw new InvalidOperationException("URL de descarga no permitida.");

            using var request = new HttpRequestMessage(HttpMethod.Get, current);
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if ((int)response.StatusCode is 301 or 302 or 303 or 307 or 308)
            {
                var next = response.Headers.Location
                    ?? throw new InvalidOperationException("El redirect no trae destino.");
                current = next.IsAbsoluteUri ? next : new Uri(current, next);
                continue;
            }

            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException($"La descarga respondió {(int)response.StatusCode}.");

            var declared = response.Content.Headers.ContentLength;
            if (declared is > 0 && declared > maxBytes)
                throw new InvalidOperationException("La descarga supera el tamaño permitido.");

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using var file = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None);
            var buffer = new byte[81920];
            long total = 0;
            while (true)
            {
                var read = await stream.ReadAsync(buffer, cancellationToken);
                if (read == 0)
                    return;

                total += read;
                if (total > maxBytes)
                    throw new InvalidOperationException("La descarga supera el tamaño permitido.");

                await file.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            }
        }

        throw new InvalidOperationException("Demasiados redirects.");
    }
}
