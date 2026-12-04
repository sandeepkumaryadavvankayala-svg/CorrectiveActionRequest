using CARManagement.Application.Modules.CARs;
using CARManagement.Application.Modules.Authentication;
using CARManagement.Infrastructure.Identity;
using CARManagement.Infrastructure.Persistence;
using CARManagement.Infrastructure.Persistence.Repositories;
using CARManagement.Infrastructure.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CARManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<CARDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("CARDatabase"),
                sql => sql.MigrationsAssembly(typeof(CARDbContext).Assembly.FullName)));

        services.AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 12;
                options.Password.RequiredUniqueChars = 4;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<CARDbContext>();

        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<ICARRepository, CARRepository>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        return services;
    }
}
