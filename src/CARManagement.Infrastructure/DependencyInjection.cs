using CARManagement.Application.Modules.CARs;
using CARManagement.Infrastructure.Persistence;
using CARManagement.Infrastructure.Persistence.Repositories;
using CARManagement.Infrastructure.Storage;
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

        services.AddScoped<ICARRepository, CARRepository>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        return services;
    }
}
