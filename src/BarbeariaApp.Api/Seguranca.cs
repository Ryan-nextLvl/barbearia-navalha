using System.Security.Claims;
using System.Threading.RateLimiting;
using BarbeariaApp.Application.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace BarbeariaApp.Api;

public static class Limites
{
    public const string Entrada = "entrada";
    public const string Escrita = "escrita";

    /// <summary>
    /// Limite por endereço IP. Atrás de um proxy (Render, Azure) é preciso configurar
    /// ForwardedHeaders, senão todos os visitantes contam como um só.
    /// </summary>
    public static IServiceCollection AddLimites(this IServiceCollection servicos, IConfiguration config)
    {
        var entrada = config.GetValue("Limites:EntradaPorMinuto", 10);
        var escrita = config.GetValue("Limites:EscritaPorMinuto", 20);

        return servicos.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddPolicy(Entrada, ctx => PorIp(ctx, entrada));
            o.AddPolicy(Escrita, ctx => PorIp(ctx, escrita));
            o.OnRejected = (ctx, cancelar) =>
            {
                ctx.HttpContext.Response.ContentType = "application/problem+json";
                return new ValueTask(ctx.HttpContext.Response.WriteAsync(
                    """{"title":"Muitas tentativas seguidas. Espere um minuto e tente de novo.","status":429}""", cancelar));
            };
        });
    }

    private static RateLimitPartition<string> PorIp(HttpContext ctx, int porMinuto) =>
        RateLimitPartition.GetFixedWindowLimiter(
            ctx.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = porMinuto, Window = TimeSpan.FromMinutes(1) });
}

public static class Sessoes
{
    /// <summary>
    /// A cada pedido confere se a conta ainda existe e se o carimbo do token é o atual,
    /// e troca os papéis do token pelos papéis de agora.
    /// </summary>
    public static Task ConferirAsync(TokenValidatedContext ctx) => ConferirInternoAsync(ctx);

    private static async Task ConferirInternoAsync(TokenValidatedContext ctx)
    {
        var principal = ctx.Principal!;
        var carimbo = principal.FindFirst("carimbo")?.Value;
        if (!Guid.TryParse(principal.FindFirst("sub")?.Value, out var id) || carimbo is null)
        {
            ctx.Fail("Sessão inválida.");
            return;
        }

        var contas = ctx.HttpContext.RequestServices.GetRequiredService<IContasService>();
        var papeis = await contas.ConferirSessaoAsync(id, carimbo);
        if (papeis is null)
        {
            ctx.Fail("Sessão encerrada.");
            return;
        }

        var identidade = (ClaimsIdentity)principal.Identity!;
        foreach (var antigo in identidade.FindAll("role").ToList())
            identidade.RemoveClaim(antigo);
        identidade.AddClaims(papeis.Select(p => new Claim("role", p)));
    }
}

public static class Cabecalhos
{
    // Google Identity Services: https://developers.google.com/identity/gsi/web/guides/get-google-api-clientid#content_security_policy
    private const string Politica =
        "default-src 'self'; " +
        "script-src 'self' 'wasm-unsafe-eval' https://accounts.google.com/gsi/client; " +
        // O botão do Google injeta estilos próprios; scripts embutidos continuam proibidos.
        "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com https://accounts.google.com/gsi/style; " +
        "font-src 'self' https://fonts.gstatic.com; " +
        "img-src 'self' data: https://*.googleusercontent.com; " +
        "connect-src 'self' https://accounts.google.com/gsi/; " +
        "frame-src https://accounts.google.com/gsi/; " +
        "frame-ancestors 'none'; base-uri 'self'; form-action 'self'; object-src 'none'";

    public static IApplicationBuilder UseCabecalhosDeSeguranca(this IApplicationBuilder app) =>
        app.Use((ctx, proximo) =>
        {
            var h = ctx.Response.Headers;
            h["X-Content-Type-Options"] = "nosniff";
            h["Referrer-Policy"] = "strict-origin-when-cross-origin";
            h["X-Frame-Options"] = "DENY";
            h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
            // O login do Google abre uma janela; same-origin a quebraria.
            h["Cross-Origin-Opener-Policy"] = "same-origin-allow-popups";
            // O Swagger usa scripts próprios e fica fora da política estrita.
            if (!ctx.Request.Path.StartsWithSegments("/swagger"))
                h["Content-Security-Policy"] = Politica;
            return proximo(ctx);
        });
}
