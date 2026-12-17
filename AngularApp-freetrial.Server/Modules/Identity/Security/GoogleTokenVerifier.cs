using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace AngularApp_freetrial.Server.Modules.Identity.Security;

public sealed class GoogleAuthOptions
{
    public const string SectionName = "Google";

    public string ClientId { get; init; } = string.Empty;
}

public sealed record GoogleUserInfo(string SubjectId, string Email, string FullName);

public sealed class GoogleTokenVerifier(IOptions<GoogleAuthOptions> options)
{
    private const string GoogleMetadataAddress = "https://accounts.google.com/.well-known/openid-configuration";

    private readonly GoogleAuthOptions _options = options.Value;
    private readonly ConfigurationManager<OpenIdConnectConfiguration> _configManager = new(
        GoogleMetadataAddress,
        new OpenIdConnectConfigurationRetriever(),
        new HttpDocumentRetriever { RequireHttps = true });

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.ClientId);
    public string? ClientId => IsConfigured ? _options.ClientId : null;

    public async Task<GoogleUserInfo?> VerifyAsync(string idToken, CancellationToken cancellationToken)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(idToken))
        {
            return null;
        }

        var openIdConfig = await _configManager.GetConfigurationAsync(cancellationToken);

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuers = ["https://accounts.google.com", "accounts.google.com"],
            ValidateAudience = true,
            ValidAudience = _options.ClientId,
            ValidateLifetime = true,
            IssuerSigningKeys = openIdConfig.SigningKeys
        };

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var principal = handler.ValidateToken(idToken, validationParameters, out _);

        var sub = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        var email = principal.FindFirstValue(JwtRegisteredClaimNames.Email);
        var emailVerified = principal.FindFirstValue("email_verified");
        var name = principal.FindFirstValue(JwtRegisteredClaimNames.Name) ?? email;

        if (string.IsNullOrWhiteSpace(sub) ||
            string.IsNullOrWhiteSpace(email) ||
            !string.Equals(emailVerified, "true", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return new GoogleUserInfo(sub, email, name!);
    }
}
