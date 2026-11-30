using System.ComponentModel.DataAnnotations;

namespace Segma.Modules.Engagement.Infrastructure;

public sealed class EngagementOptions
{
    public const string Section = "Engagement";

    /// <summary>segma-web base URL used to build confirmation links, e.g. https://segma.com</summary>
    [Required, Url]
    public string WebBaseUrl { get; set; } = "http://localhost:3000";

    [Range(1, 20)]
    public int OutboxMaxAttempts { get; set; } = 8;
}
