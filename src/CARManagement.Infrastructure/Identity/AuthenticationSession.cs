namespace CARManagement.Infrastructure.Identity;

public sealed class AuthenticationSession
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset LastActivityAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public string RefreshTokenHash { get; private set; } = string.Empty;
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    private AuthenticationSession() { }

    public AuthenticationSession(
        Guid userId,
        string refreshTokenHash,
        DateTimeOffset now,
        DateTimeOffset expiresAt,
        string? ipAddress,
        string? userAgent)
    {
        UserId = userId;
        RefreshTokenHash = refreshTokenHash;
        CreatedAt = now;
        LastActivityAt = now;
        ExpiresAt = expiresAt;
        IpAddress = ipAddress;
        UserAgent = userAgent;
    }

    public void Rotate(
        string refreshTokenHash,
        DateTimeOffset now,
        DateTimeOffset expiresAt,
        string? ipAddress,
        string? userAgent)
    {
        RefreshTokenHash = refreshTokenHash;
        LastActivityAt = now;
        ExpiresAt = expiresAt;
        IpAddress = ipAddress;
        UserAgent = userAgent;
    }

    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;
}
