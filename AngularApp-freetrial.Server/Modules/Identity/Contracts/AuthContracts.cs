namespace AngularApp_freetrial.Server.Modules.Identity.Contracts;

public sealed record RegisterRequest(string Email, string FullName, string Password);

public sealed record LoginRequest(string Email, string Password);

public sealed record GoogleLoginRequest(string IdToken);

public sealed record RefreshTokenRequest(string? RefreshToken = null);

public sealed record GoogleConfigResponse(bool Enabled, string? ClientId);

public sealed record AuthUserResponse(
    Guid Id,
    string Email,
    string FullName,
    string Role,
    string? AccessToken = null,
    string? RefreshToken = null,
    DateTimeOffset? AccessTokenExpiresAtUtc = null);
