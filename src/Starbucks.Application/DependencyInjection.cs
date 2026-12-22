using Core.Mappy;
using Core.MediatOR;
using Core.MediatOR.Contracts;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Starbucks.Application.Abstractions;

namespace Starbucks.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMappy(typeof(DependencyInjection).Assembly);
        services.AddMediatOR(typeof(DependencyInjection).Assembly);

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }
}
