using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AngularApp_freetrial.Server.Common.Web;
using AngularApp_freetrial.Server.Data;
using AngularApp_freetrial.Server.Modules.Identity.Contracts;
using AngularApp_freetrial.Server.Modules.Identity.Domain;
using AngularApp_freetrial.Server.Modules.Identity.Security;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AngularApp_freetrial.Server.Modules.Identity.Api;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth")
            .WithTags("Auth");

        group.MapPost("/register", Register)
            .RequireRateLimiting("auth")
            .Produces<AuthUserResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/login", Login)
            .RequireRateLimiting("auth")
            .Produces<AuthUserResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/google-config", GetGoogleConfig)
            .Produces<GoogleConfigResponse>(StatusCodes.Status200OK);

        group.MapPost("/google", GoogleLogin)
            .RequireRateLimiting("auth")
            .Produces<AuthUserResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPost("/refresh", Refresh)
            .Produces<AuthUserResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/logout", Logout)
            .Produces(StatusCodes.Status204NoContent);

        group.MapGet("/me", GetCurrentUser)
            .RequireAuthorization()
            .Produces<AuthUserResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return app;
    }

    private static async Task<IResult> Register(
        RegisterRequest request,
        IValidator<RegisterRequest> validator,
        AppDbContext db,
        IPasswordHasher<AppUser> passwordHasher,
        TokenService tokenService,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        if (await validator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var exists = await db.Users.AnyAsync(u => u.Email == normalizedEmail, cancellationToken);
        if (exists)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Email already registered.",
                detail: $"An account with email '{normalizedEmail}' already exists.");
        }

        var passwordHash = passwordHasher.HashPassword(null!, request.Password);
        var user = AppUser.Create(normalizedEmail, request.FullName, passwordHash);
        db.Users.Add(user);

        var session = await IssueSessionAsync(user, db, tokenService, httpContext, cancellationToken);

        return Results.Created("/api/auth/me", ToResponse(user, httpContext, session));
    }

    private static async Task<IResult> Login(
        LoginRequest request,
        IValidator<LoginRequest> validator,
        AppDbContext db,
        IPasswordHasher<AppUser> passwordHasher,
        TokenService tokenService,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        if (await validator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (user is null || !user.IsActive || string.IsNullOrEmpty(user.PasswordHash))
        {
            return InvalidCredentialsProblem();
        }

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return InvalidCredentialsProblem();
        }

        var session = await IssueSessionAsync(user, db, tokenService, httpContext, cancellationToken);

        return Results.Ok(ToResponse(user, httpContext, session));
    }

    private static IResult GetGoogleConfig(GoogleTokenVerifier googleVerifier) =>
        Results.Ok(new GoogleConfigResponse(googleVerifier.IsConfigured, googleVerifier.ClientId));

    private static async Task<IResult> GoogleLogin(
        GoogleLoginRequest request,
        IValidator<GoogleLoginRequest> validator,
        GoogleTokenVerifier googleVerifier,
        AppDbContext db,
        TokenService tokenService,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        if (await validator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        if (!googleVerifier.IsConfigured)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Google Sign-In is not configured.",
                detail: "Set Google:ClientId in User Secrets to enable Google Sign-In.");
        }

        GoogleUserInfo? googleUser;
        try
        {
            googleUser = await googleVerifier.VerifyAsync(request.IdToken, cancellationToken);
        }
        catch
        {
            return UnauthorizedProblem("Invalid or expired Google ID token.");
        }

        if (googleUser is null)
        {
            return UnauthorizedProblem("Google account email is not verified or token is invalid.");
        }

        var normalizedEmail = googleUser.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (user is null)
        {
            user = AppUser.CreateFromExternal("Google", googleUser.SubjectId, normalizedEmail, googleUser.FullName);
            db.Users.Add(user);
        }
        else
        {
            if (!user.IsActive)
            {
                return UnauthorizedProblem("User account is inactive.");
            }
            user.LinkExternalProvider("Google", googleUser.SubjectId);
        }

        var session = await IssueSessionAsync(user, db, tokenService, httpContext, cancellationToken);
        return Results.Ok(ToResponse(user, httpContext, session));
    }

    private static async Task<IResult> Refresh(
        AppDbContext db,
        TokenService tokenService,
        ILoggerFactory loggerFactory,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var plainRefreshToken = await ExtractRefreshTokenAsync(httpContext, cancellationToken);
        if (string.IsNullOrWhiteSpace(plainRefreshToken))
        {
            return UnauthorizedProblem("Refresh token missing.");
        }

        var tokenHash = TokenService.HashToken(plainRefreshToken);
        var existingToken = await db.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (existingToken is null)
        {
            return UnauthorizedProblem("Invalid refresh token.");
        }

        // Reuse detection: if a rotated/revoked token is replayed, revoke ALL active tokens for that user
        if (existingToken.IsRevoked)
        {
            var logger = loggerFactory.CreateLogger("AuthEndpoints");
            logger.LogWarning(
                "Refresh token reuse detected for UserId {UserId}. Revoking all active sessions.",
                existingToken.UserId);

            var activeTokens = await db.RefreshTokens
                .Where(t => t.UserId == existingToken.UserId && t.RevokedAtUtc == null)
                .ToListAsync(cancellationToken);

            foreach (var active in activeTokens)
            {
                active.Revoke();
            }

            await db.SaveChangesAsync(cancellationToken);
            tokenService.ClearAuthCookies(httpContext.Response, httpContext.Request);
            return UnauthorizedProblem("Session revoked due to token reuse detection.");
        }

        if (existingToken.IsExpired)
        {
            tokenService.ClearAuthCookies(httpContext.Response, httpContext.Request);
            return UnauthorizedProblem("Refresh token expired.");
        }

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == existingToken.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            return UnauthorizedProblem("User account is inactive.");
        }

        // Rotate: revoke old token and issue new one
        var (newPlainRefresh, newRefreshHash, refreshLifetime) = tokenService.CreateRefreshToken();
        existingToken.Revoke(newRefreshHash);

        var (accessToken, accessExpiresAtUtc) = tokenService.CreateAccessToken(user);
        db.RefreshTokens.Add(RefreshToken.Create(user.Id, newRefreshHash, refreshLifetime));
        await db.SaveChangesAsync(cancellationToken);

        if (!IsMobileClient(httpContext))
        {
            tokenService.AppendAuthCookies(
                httpContext.Response,
                httpContext.Request,
                accessToken,
                accessExpiresAtUtc,
                newPlainRefresh,
                refreshLifetime);
        }

        return Results.Ok(ToResponse(user, httpContext, (accessToken, newPlainRefresh, accessExpiresAtUtc)));
    }

    private static async Task<IResult> Logout(
        AppDbContext db,
        TokenService tokenService,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var plainRefreshToken = await ExtractRefreshTokenAsync(httpContext, cancellationToken);
        if (!string.IsNullOrWhiteSpace(plainRefreshToken))
        {
            var tokenHash = TokenService.HashToken(plainRefreshToken);
            var existingToken = await db.RefreshTokens
                .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

            if (existingToken is not null && !existingToken.IsRevoked)
            {
                existingToken.Revoke();
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        tokenService.ClearAuthCookies(httpContext.Response, httpContext.Request);
        return Results.NoContent();
    }

    private static IResult GetCurrentUser(ClaimsPrincipal principal)
    {
        var sub = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var email = principal.FindFirstValue(JwtRegisteredClaimNames.Email)
            ?? principal.FindFirstValue(ClaimTypes.Email);
        var name = principal.FindFirstValue(JwtRegisteredClaimNames.Name)
            ?? principal.FindFirstValue(ClaimTypes.Name);
        var role = principal.FindFirstValue(ClaimTypes.Role) ?? "Customer";

        if (!Guid.TryParse(sub, out var userId) || string.IsNullOrEmpty(email))
        {
            return UnauthorizedProblem("Invalid user claims.");
        }

        return Results.Ok(new AuthUserResponse(userId, email, name ?? email, role));
    }

    private static async Task<(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAtUtc)> IssueSessionAsync(
        AppUser user,
        AppDbContext db,
        TokenService tokenService,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var (accessToken, accessExpiresAtUtc) = tokenService.CreateAccessToken(user);
        var (plainRefresh, refreshHash, refreshLifetime) = tokenService.CreateRefreshToken();

        db.RefreshTokens.Add(RefreshToken.Create(user.Id, refreshHash, refreshLifetime));
        await db.SaveChangesAsync(cancellationToken);

        if (!IsMobileClient(httpContext))
        {
            tokenService.AppendAuthCookies(
                httpContext.Response,
                httpContext.Request,
                accessToken,
                accessExpiresAtUtc,
                plainRefresh,
                refreshLifetime);
        }

        return (accessToken, plainRefresh, accessExpiresAtUtc);
    }

    private static bool IsMobileClient(HttpContext httpContext) =>
        httpContext.Request.Headers["X-Client-Type"].ToString()
            .Equals("mobile", StringComparison.OrdinalIgnoreCase);

    private static async Task<string?> ExtractRefreshTokenAsync(
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        if (httpContext.Request.Cookies.TryGetValue(TokenService.RefreshCookieName, out var cookieToken)
            && !string.IsNullOrWhiteSpace(cookieToken))
        {
            return cookieToken;
        }

        if (httpContext.Request.HasJsonContentType())
        {
            try
            {
                var body = await httpContext.Request.ReadFromJsonAsync<RefreshTokenRequest>(cancellationToken);
                if (!string.IsNullOrWhiteSpace(body?.RefreshToken))
                {
                    return body.RefreshToken;
                }
            }
            catch
            {
                return null;
            }
        }

        return null;
    }

    private static IResult InvalidCredentialsProblem() =>
        Results.Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Invalid credentials.",
            detail: "Email or password is incorrect.");

    private static IResult UnauthorizedProblem(string detail) =>
        Results.Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Unauthorized.",
            detail: detail);

    private static AuthUserResponse ToResponse(
        AppUser user,
        HttpContext httpContext,
        (string AccessToken, string RefreshToken, DateTimeOffset ExpiresAtUtc) session) =>
        IsMobileClient(httpContext)
            ? new AuthUserResponse(
                user.Id,
                user.Email,
                user.FullName,
                user.Role,
                session.AccessToken,
                session.RefreshToken,
                session.ExpiresAtUtc)
            : new AuthUserResponse(user.Id, user.Email, user.FullName, user.Role);
}
