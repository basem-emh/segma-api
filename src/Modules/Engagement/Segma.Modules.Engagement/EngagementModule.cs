using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Segma.Common.Infrastructure;
using Segma.Modules.Engagement.Application;
using Segma.Modules.Engagement.Infrastructure;

namespace Segma.Modules.Engagement;

public static class EngagementModule
{
    public static IServiceCollection AddEngagementModule(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<EngagementDbContext>((sp, o) => o
            .UseSqlServer(config.GetConnectionString("Segma"), sql => sql.MigrationsHistoryTable("__ef_migrations", EngagementDbContext.Schema))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(sp.GetRequiredService<AuditInterceptor>()));

        services.AddOptions<EngagementOptions>()
            .Bind(config.GetSection(EngagementOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddValidatorsFromAssemblyContaining<JoinWaitlistValidator>(includeInternalTypes: true);
        services.AddScoped<JoinWaitlistHandler>();
        services.AddScoped<ConfirmWaitlistHandler>();
        services.AddScoped<AdminWaitlistQueries>();
        services.AddHostedService<OutboxDispatcher>();
        return services;
    }
}
