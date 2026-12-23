using Microsoft.Extensions.Options;
using Starbucks.Api.Options;
using AppCorsOptions = Starbucks.Api.Options.CorsOptions;
using FrameworkCorsOptions = Microsoft.AspNetCore.Cors.Infrastructure.CorsOptions;

namespace Starbucks.Api.Infrastructure;

public static class CorsDependencyInjection
{
    public static IServiceCollection AddCorsPolicy(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<AppCorsOptions>()
            .Bind(configuration.GetSection(AppCorsOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => options.AllowedOrigins.All(origin => !string.IsNullOrWhiteSpace(origin) && origin != "*"),
                "Cors:AllowedOrigins must contain non-empty, explicit origins (no '*').")
            .ValidateOnStart();

        services.AddCors();
        services.AddOptions<FrameworkCorsOptions>()
            .Configure<IOptions<AppCorsOptions>>((cors, appCors) =>
                cors.AddPolicy(AppCorsOptions.PolicyName, policy =>
                    policy.WithOrigins(appCors.Value.AllowedOrigins)
                          .AllowAnyHeader()
                          .AllowAnyMethod()));

        return services;
    }
}
