using AngularApp_freetrial.Server.Common.Domain;

namespace AngularApp_freetrial.Server.Modules.Identity.Domain;

public sealed class AppUser : AuditableEntity
{
    private AppUser() { }

    public string Email { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string? PasswordHash { get; private set; }
    public string Role { get; private set; } = "Customer";
    public string? ExternalProvider { get; private set; }
    public string? ExternalSubjectId { get; private set; }
    public bool IsActive { get; private set; }

    public static AppUser Create(string email, string fullName, string passwordHash, string role = "Customer")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        return new AppUser
        {
            Id = Guid.CreateVersion7(),
            Email = email.Trim().ToLowerInvariant(),
            FullName = fullName.Trim(),
            PasswordHash = passwordHash,
            Role = role,
            IsActive = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
    }

    public static AppUser CreateFromExternal(string provider, string subjectId, string email, string fullName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);
        ArgumentException.ThrowIfNullOrWhiteSpace(subjectId);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);

        return new AppUser
        {
            Id = Guid.CreateVersion7(),
            Email = email.Trim().ToLowerInvariant(),
            FullName = fullName.Trim(),
            PasswordHash = null,
            Role = "Customer",
            ExternalProvider = provider.Trim(),
            ExternalSubjectId = subjectId.Trim(),
            IsActive = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
    }

    public void LinkExternalProvider(string provider, string subjectId)
    {
        if (string.IsNullOrWhiteSpace(ExternalProvider))
        {
            ExternalProvider = provider.Trim();
            ExternalSubjectId = subjectId.Trim();
            UpdatedAtUtc = DateTimeOffset.UtcNow;
        }
    }
}

public sealed class RefreshToken
{
    private RefreshToken() { }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }

    public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresAtUtc;
    public bool IsRevoked => RevokedAtUtc.HasValue;
    public bool IsActive => !IsRevoked && !IsExpired;

    public static RefreshToken Create(Guid userId, string tokenHash, TimeSpan lifetime)
    {
        return new RefreshToken
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            TokenHash = tokenHash,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.Add(lifetime)
        };
    }

    public void Revoke(string? replacedByTokenHash = null)
    {
        if (RevokedAtUtc.HasValue) return;
        RevokedAtUtc = DateTimeOffset.UtcNow;
        ReplacedByTokenHash = replacedByTokenHash;
    }
}
