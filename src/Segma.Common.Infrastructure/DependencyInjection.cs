using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Segma.SharedKernel;

namespace Segma.Common.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCommonInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AuditInterceptor>();

        services.AddOptions<EmailOptions>().Bind(config.GetSection(EmailOptions.Section)).ValidateOnStart();
        if (string.Equals(config[$"{EmailOptions.Section}:Provider"], "Smtp", StringComparison.OrdinalIgnoreCase))
            services.AddScoped<IEmailSender, SmtpEmailSender>();
        else
            services.AddScoped<IEmailSender, LoggingEmailSender>();

        services.AddOptions<TurnstileOptions>().Bind(config.GetSection(TurnstileOptions.Section)).ValidateOnStart();
        services.AddHttpClient<ICaptchaVerifier, TurnstileVerifier>(c => c.Timeout = TimeSpan.FromSeconds(10));
        return services;
    }
}
