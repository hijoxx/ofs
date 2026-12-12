using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Incidents.Teams;

public sealed class BotIdentityOptions
{
    public const string SectionName = "Bot";

    /// <summary>Client ID de l'application Entra (mono-tenant) liée à la ressource Azure Bot.</summary>
    [Required]
    public string ClientId { get; init; } = string.Empty;

    [Required]
    public string TenantId { get; init; } = string.Empty;
}

/// <summary>
/// Valide les jetons des requêtes entrantes (service de bot Microsoft, ou Entra ID de votre tenant).
/// Tout ce qui n'est pas signé pour CE bot dans CE tenant est rejeté avant d'atteindre le code.
/// À confronter à la documentation Microsoft 365 Agents SDK au moment du déploiement.
/// </summary>
public static class BotAuthentication
{
    private const string BotFrameworkIssuer = "https://api.botframework.com";

    public static void Configure(IHostApplicationBuilder builder)
    {
        BotIdentityOptions bot = builder.Configuration.GetSection(BotIdentityOptions.SectionName).Get<BotIdentityOptions>()
            ?? throw new InvalidOperationException("Section de configuration « Bot » manquante.");

        ConfigurationManager<OpenIdConnectConfiguration> botFramework = Metadata("https://login.botframework.com/v1/.well-known/openidconfiguration");
        ConfigurationManager<OpenIdConnectConfiguration> entra = Metadata($"https://login.microsoftonline.com/{bot.TenantId}/v2.0/.well-known/openid-configuration");

        builder.Services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options => options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuers = [BotFrameworkIssuer, $"https://sts.windows.net/{bot.TenantId}/", $"https://login.microsoftonline.com/{bot.TenantId}/v2.0"],
                ValidateAudience = true,
                ValidAudience = bot.ClientId,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(5),
                ValidateIssuerSigningKey = true,
                IssuerSigningKeyResolver = (_, securityToken, _, _) =>
                    (securityToken.Issuer == BotFrameworkIssuer ? botFramework : entra)
                        .GetConfigurationAsync(CancellationToken.None).GetAwaiter().GetResult().SigningKeys,
            });
        builder.Services.AddAuthorization();
    }

    private static ConfigurationManager<OpenIdConnectConfiguration> Metadata(string address) =>
        new(address, new OpenIdConnectConfigurationRetriever(), new HttpDocumentRetriever { RequireHttps = true });
}
