using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AngularApp_freetrial.Server.Modules.Identity.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AngularApp_freetrial.Server.Modules.Identity.Security;

public sealed class TokenService(
    IOptions<JwtOptions> options,
    IHostEnvironment environment)
{
    public const string AccessCookieName = "access_token";
    public const string RefreshCookieName = "refresh_token";

    private readonly JwtOptions _jwt = options.Value;

    public (string Token, DateTimeOffset ExpiresAtUtc) CreateAccessToken(AppUser user)
    {
        var expiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(_jwt.AccessTokenMinutes);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Name, user.FullName),
            new(ClaimTypes.Role, user.Role),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        ];

        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAtUtc.UtcDateTime,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAtUtc);
    }

    public (string PlainToken, string TokenHash, TimeSpan Lifetime) CreateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        var plainToken = Base64UrlEncoder.Encode(bytes);
        var tokenHash = HashToken(plainToken);
        return (plainToken, tokenHash, TimeSpan.FromDays(_jwt.RefreshTokenDays));
    }

    public static string HashToken(string plainToken)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(plainToken));
        return Convert.ToHexStringLower(hashBytes);
    }

    public void AppendAuthCookies(
        HttpResponse response,
        HttpRequest request,
        string accessToken,
        DateTimeOffset accessExpiresAtUtc,
        string refreshToken,
        TimeSpan refreshLifetime)
    {
        var isHttps = request.IsHttps || !environment.IsDevelopment();

        response.Cookies.Append(AccessCookieName, accessToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = isHttps,
            SameSite = SameSiteMode.Lax,
            Expires = accessExpiresAtUtc,
            Path = "/"
        });

        response.Cookies.Append(RefreshCookieName, refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = isHttps,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.Add(refreshLifetime),
            Path = "/api/auth"
        });
    }

    public void ClearAuthCookies(HttpResponse response, HttpRequest request)
    {
        var isHttps = request.IsHttps || !environment.IsDevelopment();

        response.Cookies.Delete(AccessCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = isHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/"
        });

        response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = isHttps,
            SameSite = SameSiteMode.Strict,
            Path = "/api/auth"
        });
    }
}
