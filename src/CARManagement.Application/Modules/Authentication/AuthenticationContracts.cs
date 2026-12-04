using System.ComponentModel.DataAnnotations;

namespace CARManagement.Application.Modules.Authentication;

/// <summary>Configuration used to issue and validate JWT access tokens.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "CARManagement";
    public string Audience { get; set; } = "CARManagement.Client";
    public string SigningKey { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 14;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Issuer) || string.IsNullOrWhiteSpace(Audience))
            throw new InvalidOperationException("JWT issuer and audience must be configured.");

        if (System.Text.Encoding.UTF8.GetByteCount(SigningKey) < 32)
            throw new InvalidOperationException("Jwt:SigningKey must contain at least 32 UTF-8 bytes.");

        if (AccessTokenMinutes is < 1 or > 60 || RefreshTokenDays is < 1 or > 90)
            throw new InvalidOperationException("JWT token lifetimes are outside the allowed range.");
    }
}

/// <summary>Payload for creating a user account.</summary>
public sealed record RegisterRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public required string Email { get; init; }

    [Required, MinLength(12), MaxLength(128)]
    public required string Password { get; init; }

    [Required, MinLength(1), MaxLength(100)]
    public required string DisplayName { get; init; }
}

/// <summary>Payload for signing in to an account.</summary>
public sealed record LoginRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public required string Email { get; init; }

    [Required, MaxLength(128)]
    public required string Password { get; init; }
}

/// <summary>Payload for exchanging a refresh token for a new token pair.</summary>
public sealed record RefreshTokenRequest
{
    [Required]
    public required string RefreshToken { get; init; }
}

/// <summary>Authentication tokens and user details returned after sign-in.</summary>
public sealed record AuthenticationResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    Guid SessionId,
    AuthenticatedUserResponse User);

/// <summary>Identity and roles for the authenticated user.</summary>
public sealed record AuthenticatedUserResponse(
    Guid Id,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles);

/// <summary>Result of an account registration attempt.</summary>
public sealed record RegistrationResult(
    AuthenticationResponse? Authentication,
    IReadOnlyList<string> Errors);

/// <summary>Details about an active or recently revoked login session.</summary>
public sealed record SessionResponse(
    Guid Id,
    DateTimeOffset CreatedAt,
    DateTimeOffset LastActivityAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? RevokedAt,
    string? IpAddress,
    string? UserAgent,
    bool IsCurrent);

/// <summary>Authentication and session operations for an application user.</summary>
public interface IAuthenticationService
{
    Task<RegistrationResult> RegisterAsync(
        RegisterRequest request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken);

    Task<AuthenticationResponse?> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken);

    Task<AuthenticationResponse?> RefreshAsync(
        string refreshToken,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<SessionResponse>> GetSessionsAsync(
        Guid userId,
        Guid? currentSessionId,
        CancellationToken cancellationToken);

    Task<SessionResponse?> GetSessionAsync(
        Guid userId,
        Guid sessionId,
        Guid? currentSessionId,
        CancellationToken cancellationToken);

    Task<bool> RevokeSessionAsync(
        Guid userId,
        Guid sessionId,
        CancellationToken cancellationToken);

    Task<int> RevokeUserSessionsAsync(
        Guid userId,
        CancellationToken cancellationToken);
}
