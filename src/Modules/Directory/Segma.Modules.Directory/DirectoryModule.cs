using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Segma.Common.Infrastructure;
using Segma.Modules.Directory.Contracts;
using Segma.Modules.Directory.Infrastructure;

namespace Segma.Modules.Directory;

public static class DirectoryModule
{
    public static IServiceCollection AddDirectoryModule(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<DirectoryDbContext>((sp, o) => o
            .UseSqlServer(config.GetConnectionString("Segma"), sql => sql.MigrationsHistoryTable("__ef_migrations", DirectoryDbContext.Schema))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(sp.GetRequiredService<AuditInterceptor>()));
        services.AddScoped<IPeopleDirectory, PeopleDirectory>();
        return services;
    }
}
