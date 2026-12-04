using CARManagement.Infrastructure;
using CARManagement.Application.Modules.Authentication;
using CARManagement.Infrastructure.Persistence;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? new JwtOptions();
var generatedDevelopmentSigningKey = false;
if (string.IsNullOrWhiteSpace(jwtOptions.SigningKey) && builder.Environment.IsDevelopment())
{
    jwtOptions.SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    builder.Configuration[$"{JwtOptions.SectionName}:SigningKey"] = jwtOptions.SigningKey;
    generatedDevelopmentSigningKey = true;
}

jwtOptions.Validate();
builder.Services.Configure<JwtOptions>(
    builder.Configuration.GetSection(JwtOptions.SectionName));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter a JWT access token."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});
builder.Services.AddHealthChecks();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var sessionId = context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sid);
                if (!Guid.TryParse(userId, out var parsedUserId)
                    || !Guid.TryParse(sessionId, out var parsedSessionId))
                {
                    context.Fail("The access token has no valid user or session identity.");
                    return;
                }

                var dbContext = context.HttpContext.RequestServices.GetRequiredService<CARDbContext>();
                var isActive = await dbContext.AuthenticationSessions
                    .AnyAsync(session =>
                        session.Id == parsedSessionId
                        && session.UserId == parsedUserId
                        && session.RevokedAt == null
                        && session.ExpiresAt > DateTimeOffset.UtcNow,
                        context.HttpContext.RequestAborted);

                if (!isActive)
                    context.Fail("The access token session is no longer active.");
            }
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.AddCors(options =>
{
    var angularOrigins = builder.Configuration.GetSection("Cors:AngularOrigins").Get<string[]>()
        ?? new[] { builder.Configuration["Cors:AngularOrigin"] ?? "http://localhost:4200" };

    options.AddPolicy("AngularClient", policy =>
        policy.WithOrigins(angularOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

if (generatedDevelopmentSigningKey)
{
    app.Logger.LogWarning(
        "Jwt:SigningKey was not configured. A temporary development key was generated; issued tokens will be invalid after the API restarts. Configure a persistent key with .NET user-secrets.");
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AngularClient");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();
