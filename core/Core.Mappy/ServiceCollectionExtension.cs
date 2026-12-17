using System.Reflection;
using Core.Mappy.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace Core.Mappy;

public static class ServiceCollectionExtension
{
     public static IServiceCollection AddMappy(this IServiceCollection services, params Assembly[] assemblies)
     {
          var mapper = new Mapper();
          foreach (var assembly in assemblies)
          {
               mapper.RegisterMappings(assembly);
          }

          services.AddSingleton<IMapper>(mapper);
          return services;
     }
     public static IMapper  RegisterMappings(this IMapper mapper, Assembly assembly)
     {
          var mappingProfiles = assembly.GetTypes()
               .Where(t => typeof(IMappingProfile).IsAssignableFrom(t) && t.IsClass && !t.IsAbstract);
          foreach (var profileType in mappingProfiles)
          {
               var profileInstance = Activator.CreateInstance(profileType);
               if (profileInstance is IMappingProfile profile)
               {
                    profile.Configure(mapper);
               }
          }
          return mapper;
     }
}