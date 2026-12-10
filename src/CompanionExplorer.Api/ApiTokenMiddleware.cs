using CompanionExplorer.Core;

namespace CompanionExplorer.Api;

public static class ApiTokenMiddleware
{
    public static string ResolveToken(WebApplicationBuilder builder)
    {
        var configured = builder.Configuration[ApiAccessToken.EnvironmentVariable];
        if (string.IsNullOrWhiteSpace(configured) && builder.Environment.IsDevelopment())
            configured = ApiTokenFile.LoadOrCreate(builder.Configuration["COMPANION_DATA_DIR"]);

        if (!ApiAccessToken.IsWellFormed(configured))
            throw new InvalidOperationException("El núcleo local no arranca sin el token que le pasa el Host.");

        return configured!;
    }

    public static void UseApiToken(this WebApplication app, string token)
    {
        app.Use(async (context, next) =>
        {
            var bearer = ApiAccessToken.ReadBearer(context.Request.Headers.Authorization.ToString());
            context.Request.Cookies.TryGetValue(ApiAccessToken.CookieName, out var cookie);
            var bearerOk = ApiAccessToken.EqualsConstantTime(bearer, token);
            var cookieOk = ApiAccessToken.EqualsConstantTime(cookie, token);

            if (!bearerOk && !cookieOk)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            // La cookie alcanza para GET/HEAD (imágenes y video). Un POST exige el encabezado,
            // así un formulario ciego no dispara el actualizador ni escribe la clave.
            if (!bearerOk && !HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            await next(context);
        });
    }
}
