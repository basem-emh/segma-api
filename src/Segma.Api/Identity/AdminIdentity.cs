using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Segma.Api.Identity;

/// <summary>Internal SEGMA team accounts only (Level 0). Public user accounts arrive in Level 1 with a separate identity provider (ADR-0002).</summary>
public sealed class AdminUser : IdentityUser<Guid>
{
    public AdminUser() => Id = Guid.CreateVersion7();
}

internal sealed class AdminDbContext(DbContextOptions<AdminDbContext> options)
    : IdentityDbContext<AdminUser, IdentityRole<Guid>, Guid>(options)
{
    public const string Schema = "identity";

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(Schema);
    }
}

public sealed class AdminSeedOptions
{
    public const string Section = "AdminSeed";
    public string? Email { get; set; }
    /// <summary>Only from user-secrets / secret manager. Used once, when no admin exists.</summary>
    public string? InitialPassword { get; set; }
    /// <summary>Standards §9.1: 2FA is mandatory for admin accounts. Disable only in Development.</summary>
    public bool RequireMfa { get; set; } = true;
}

internal static class Roles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Editor = "Editor";
}
