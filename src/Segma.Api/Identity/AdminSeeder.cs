using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Segma.Api.Identity;

/// <summary>Creates the roles and the first SuperAdmin if none exists. Idempotent.</summary>
internal sealed partial class AdminSeeder(IServiceScopeFactory scopes, IOptions<AdminSeedOptions> options, ILogger<AdminSeeder> logger)
{
    public async Task SeedAsync(CancellationToken ct)
    {
        var o = options.Value;
        if (string.IsNullOrWhiteSpace(o.Email) || string.IsNullOrWhiteSpace(o.InitialPassword)) return;

        await using var scope = scopes.CreateAsyncScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();

        foreach (var role in new[] { Roles.SuperAdmin, Roles.Editor })
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole<Guid>(role));

        if ((await users.GetUsersInRoleAsync(Roles.SuperAdmin)).Count > 0) return;

        var user = new AdminUser { UserName = o.Email, Email = o.Email, EmailConfirmed = true };
        var created = await users.CreateAsync(user, o.InitialPassword);
        if (!created.Succeeded)
        {
            LogSeedFailed(logger, string.Join("; ", created.Errors.Select(e => e.Code)));
            return;
        }
        await users.AddToRoleAsync(user, Roles.SuperAdmin);
        LogSeeded(logger, o.Email);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "SuperAdmin seed failed: {Errors}")]
    private static partial void LogSeedFailed(ILogger logger, string errors);

    [LoggerMessage(Level = LogLevel.Information, Message = "SuperAdmin {Email} created — enable 2FA on first login")]
    private static partial void LogSeeded(ILogger logger, string email);
}
