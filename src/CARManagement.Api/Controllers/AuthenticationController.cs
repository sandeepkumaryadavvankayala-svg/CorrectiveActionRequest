using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using CARManagement.Application.Modules.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CARManagement.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthenticationController : ControllerBase
{
    private readonly IAuthenticationService _authenticationService;

    public AuthenticationController(IAuthenticationService authenticationService) =>
        _authenticationService = authenticationService;

    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType<AuthenticationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authenticationService.RegisterAsync(
            request, GetIpAddress(), GetUserAgent(), cancellationToken);

        if (result.Authentication is null)
        {
            var errors = result.Errors
                .Select((error, index) => new { Key = $"Registration{index}", Error = error })
                .GroupBy(item => item.Key)
                .ToDictionary(group => group.Key, group => group.Select(item => item.Error).ToArray());
            return BadRequest(new ValidationProblemDetails(errors));
        }

        return CreatedAtAction(
            nameof(GetSession),
            new { sessionId = result.Authentication.SessionId },
            result.Authentication);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<AuthenticationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _authenticationService.LoginAsync(
            request, GetIpAddress(), GetUserAgent(), cancellationToken);

        return response is null
            ? Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Invalid email or password."
            })
            : Ok(response);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    [ProducesResponseType<AuthenticationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(
        RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _authenticationService.RefreshAsync(
            request.RefreshToken, GetIpAddress(), GetUserAgent(), cancellationToken);

        return response is null
            ? Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "The refresh token is invalid, expired, or revoked."
            })
            : Ok(response);
    }

    [HttpGet("sessions")]
    [ProducesResponseType<IReadOnlyList<SessionResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSessions(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var sessions = await _authenticationService.GetSessionsAsync(
            userId, GetSessionId(), cancellationToken);
        return Ok(sessions);
    }

    [HttpGet("sessions/{sessionId:guid}")]
    [ProducesResponseType<SessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSession(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var session = await _authenticationService.GetSessionAsync(
            userId, sessionId, GetSessionId(), cancellationToken);
        return session is null ? NotFound() : Ok(session);
    }

    [HttpDelete("sessions/{sessionId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeSession(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var revoked = await _authenticationService.RevokeSessionAsync(
            userId, sessionId, cancellationToken);
        return revoked ? NoContent() : NotFound();
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("users/{userId:guid}/sessions")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RevokeUserSessions(
        Guid userId,
        CancellationToken cancellationToken)
    {
        await _authenticationService.RevokeUserSessionsAsync(userId, cancellationToken);
        return NoContent();
    }

    private string? GetIpAddress() => HttpContext.Connection.RemoteIpAddress?.ToString();

    private string? GetUserAgent()
    {
        var value = Request.Headers.UserAgent.ToString();
        return value.Length <= 512 ? value : value[..512];
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    private Guid? GetSessionId() =>
        Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sid), out var sessionId)
            ? sessionId
            : null;
}
