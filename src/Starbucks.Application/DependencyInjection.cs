using Core.Mappy;
using Core.MediatOR;
using Microsoft.Extensions.DependencyInjection;

namespace Starbucks.Application;

public static class  DependencyInjection
{

    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMappy(typeof(DependencyInjection).Assembly);
        services.AddMediatOR(typeof(DependencyInjection).Assembly);
        return services;
    }
}
