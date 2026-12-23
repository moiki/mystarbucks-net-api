using System.ComponentModel.DataAnnotations;

namespace Starbucks.Api.Options;

public sealed class CorsOptions
{
    public const string SectionName = "Cors";
    public const string PolicyName = "StarbucksCorsPolicy";

    [Required, MinLength(1)]
    public string[] AllowedOrigins { get; init; } = [];
}
