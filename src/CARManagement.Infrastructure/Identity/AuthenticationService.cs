using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CARManagement.Application.Modules.Authentication;
using CARManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CARManagement.Infrastructure.Identity;

public sealed class AuthenticationService : IAuthenticationService
{
    private const string DefaultUserRole = "User";
    private readonly CARDbContext _dbContext;
    private readonly UserManager<AppUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly JwtOptions _jwtOptions;

    public AuthenticationService(
        CARDbContext dbContext,
        UserManager<AppUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        IOptions<JwtOptions> jwtOptions)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _roleManager = roleManager;
        _jwtOptions = jwtOptions.Value;
    }

    public async Task<RegistrationResult> RegisterAsync(
        RegisterRequest request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.DisplayName))
            return new RegistrationResult(null, ["Display name cannot be blank."]);

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser is not null)
            return new RegistrationResult(null, ["An account with this email already exists."]);

        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = request.Email,
            Email = request.Email,
            DisplayName = request.DisplayName.Trim()
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
            return new RegistrationResult(null, createResult.Errors.Select(error => error.Description).ToArray());

        await EnsureRoleExistsAsync(DefaultUserRole);
        var roleResult = await _userManager.AddToRoleAsync(user, DefaultUserRole);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return new RegistrationResult(null, roleResult.Errors.Select(error => error.Description).ToArray());
        }

        var authentication = await CreateSessionAsync(
            user, ipAddress, userAgent, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new RegistrationResult(authentication, Array.Empty<string>());
    }

    public async Task<AuthenticationResponse?> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null || await _userManager.IsLockedOutAsync(user))
            return null;

        if (!await _userManager.CheckPasswordAsync(user, request.Password))
        {
            await _userManager.AccessFailedAsync(user);
            return null;
        }

        await _userManager.ResetAccessFailedCountAsync(user);
        return await CreateSessionAsync(user, ipAddress, userAgent, cancellationToken);
    }

    public async Task<AuthenticationResponse?> RefreshAsync(
        string refreshToken,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken)
    {
        var tokenHash = HashToken(refreshToken);
        var now = DateTimeOffset.UtcNow;
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var session = await _dbContext.AuthenticationSessions
            .SingleOrDefaultAsync(
                item => item.RefreshTokenHash == tokenHash
                    && item.RevokedAt == null
                    && item.ExpiresAt > now,
                cancellationToken);
        if (session is null)
            return null;

        var user = await _userManager.FindByIdAsync(session.UserId.ToString());
        if (user is null || await _userManager.IsLockedOutAsync(user))
            return null;

        var roles = await _userManager.GetRolesAsync(user);
        var newRefreshToken = CreateRefreshToken();
        var expiresAt = now.AddDays(_jwtOptions.RefreshTokenDays);
        session.Rotate(HashToken(newRefreshToken), now, expiresAt, ipAddress, userAgent);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return null;
        }

        return CreateAuthenticationResponse(user, roles, session.Id, newRefreshToken, now, expiresAt);
    }

    public async Task<IReadOnlyList<SessionResponse>> GetSessionsAsync(
        Guid userId,
        Guid? currentSessionId,
        CancellationToken cancellationToken)
    {
        var since = DateTimeOffset.UtcNow.AddDays(-30);
        var sessions = await _dbContext.AuthenticationSessions
            .AsNoTracking()
            .Where(session => session.UserId == userId && session.CreatedAt >= since)
            .OrderByDescending(session => session.LastActivityAt)
            .Take(50)
            .ToListAsync(cancellationToken);

        return sessions.Select(session => ToSessionResponse(session, currentSessionId)).ToArray();
    }

    public async Task<SessionResponse?> GetSessionAsync(
        Guid userId,
        Guid sessionId,
        Guid? currentSessionId,
        CancellationToken cancellationToken)
    {
        var session = await _dbContext.AuthenticationSessions
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.UserId == userId && item.Id == sessionId,
                cancellationToken);
        return session is null ? null : ToSessionResponse(session, currentSessionId);
    }

    public async Task<bool> RevokeSessionAsync(
        Guid userId,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var session = await _dbContext.AuthenticationSessions
            .SingleOrDefaultAsync(
                item => item.UserId == userId && item.Id == sessionId,
                cancellationToken);
        if (session is null || session.RevokedAt is not null)
            return false;

        session.Revoke(DateTimeOffset.UtcNow);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<int> RevokeUserSessionsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var sessions = await _dbContext.AuthenticationSessions
            .Where(session => session.UserId == userId && session.RevokedAt == null)
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        foreach (var session in sessions)
            session.Revoke(now);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return sessions.Count;
    }

    private async Task<AuthenticationResponse> CreateSessionAsync(
        AppUser user,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var refreshToken = CreateRefreshToken();
        var refreshExpiresAt = now.AddDays(_jwtOptions.RefreshTokenDays);
        var session = new AuthenticationSession(
            user.Id, HashToken(refreshToken), now, refreshExpiresAt, ipAddress, userAgent);

        _dbContext.AuthenticationSessions.Add(session);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var roles = await _userManager.GetRolesAsync(user);
        return CreateAuthenticationResponse(
            user, roles, session.Id, refreshToken, now, refreshExpiresAt);
    }

    private AuthenticationResponse CreateAuthenticationResponse(
        AppUser user,
        IEnumerable<string> roles,
        Guid sessionId,
        string refreshToken,
        DateTimeOffset now,
        DateTimeOffset refreshExpiresAt)
    {
        var accessExpiresAt = now.AddMinutes(_jwtOptions.AccessTokenMinutes);
        var userRoles = roles.ToArray();
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.DisplayName),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Sid, sessionId.ToString())
        };
        claims.AddRange(userRoles.Select(role => new Claim(ClaimTypes.Role, role)));

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.SigningKey));
        var signingCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: accessExpiresAt.UtcDateTime,
            signingCredentials: signingCredentials);
        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);

        return new AuthenticationResponse(
            accessToken,
            accessExpiresAt,
            refreshToken,
            refreshExpiresAt,
            sessionId,
            new AuthenticatedUserResponse(user.Id, user.Email ?? string.Empty, user.DisplayName, userRoles));
    }

    private async Task EnsureRoleExistsAsync(string roleName)
    {
        if (await _roleManager.RoleExistsAsync(roleName))
            return;

        var result = await _roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
        if (!result.Succeeded && !await _roleManager.RoleExistsAsync(roleName))
            throw new InvalidOperationException($"Could not create the default '{roleName}' role.");
    }

    private static SessionResponse ToSessionResponse(
        AuthenticationSession session,
        Guid? currentSessionId) =>
        new(
            session.Id,
            session.CreatedAt,
            session.LastActivityAt,
            session.ExpiresAt,
            session.RevokedAt,
            session.IpAddress,
            session.UserAgent,
            session.Id == currentSessionId);

    private static string CreateRefreshToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
