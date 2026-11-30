using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Segma.Api.Identity;
using Segma.Modules.Directory.Infrastructure;
using Segma.Modules.Engagement.Infrastructure;
using Segma.SharedKernel;
using Testcontainers.MsSql;
using Xunit;

namespace Segma.IntegrationTests;

/// <summary>Real SQL Server in Docker (standards §11: no EF InMemory).</summary>
public sealed class SegmaApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _db = new MsSqlBuilder().WithImage("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public IEmailSender Email { get; } = Substitute.For<IEmailSender>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Segma", _db.GetConnectionString());
        builder.UseSetting("Engagement:WebBaseUrl", "http://localhost:3000");
        builder.UseSetting("Email:Provider", "Log");
        builder.UseSetting("AdminSeed:RequireMfa", "false");
        builder.UseSetting("RateLimits:WaitlistJoinPerMinute", "1000");
        builder.ConfigureServices(s =>
        {
            s.RemoveAll<IEmailSender>();
            s.AddSingleton(Email);
            // The outbox is driven explicitly by tests (keep the web host's own hosted services).
            foreach (var d in s.Where(d => d.ServiceType == typeof(IHostedService) && d.ImplementationType == typeof(OutboxDispatcher)).ToList())
                s.Remove(d);
        });
    }

    public async Task InitializeAsync()
    {
        await _db.StartAsync();
        using var scope = Services.CreateScope();
        // Tests build the schema directly; real environments apply reviewed migrations (README).
        foreach (var ctx in new DbContext[]
                 {
                     scope.ServiceProvider.GetRequiredService<DirectoryDbContext>(),
                     scope.ServiceProvider.GetRequiredService<EngagementDbContext>(),
                     scope.ServiceProvider.GetRequiredService<AdminDbContext>(),
                 })
        {
            var schema = ctx.Model.GetDefaultSchema();
            await ctx.Database.ExecuteSqlRawAsync($"IF SCHEMA_ID(N'{schema}') IS NULL EXEC(N'CREATE SCHEMA [{schema}]')");
            await ctx.Database.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();
        }
    }

    Task IAsyncLifetime.DisposeAsync() => _db.DisposeAsync().AsTask();
}
