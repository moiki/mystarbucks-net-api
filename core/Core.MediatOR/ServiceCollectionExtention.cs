using System.Reflection;
using Core.MediatOR.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Scrutor;

namespace Core.MediatOR;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddMediatOR(this IServiceCollection services, params Assembly[] assemblies)
    {

        services.AddScoped<IMediator, Mediator>();
        services.Scan(scan => scan.FromAssemblies(assemblies)
                     .AddClasses(c => c.AssignableTo(typeof(IRequestHandler<,>)))
                     .AsImplementedInterfaces()
                      .WithTransientLifetime()
                     );
//        services.Scan(scan => scan.FromAssemblies(assemblies)
//                     .AddClasses(c => c.AssignableTo(typeof (IPipelineBehavior<,>)))
//                     .AsImplementedInterfaces()
//                     .WithTransientLifetime());
        return services;  
    }
}
 
