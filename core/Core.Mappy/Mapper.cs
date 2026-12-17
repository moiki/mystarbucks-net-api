using System.Collections;
using System.Reflection;
using Core.Mappy.Configuration;
using Core.Mappy.Interfaces;

namespace Core.Mappy;

public class Mapper : IMapper
{
    private static readonly Type[] SupportedCollectionDefinitions =
    [
        typeof(IEnumerable<>),
        typeof(ICollection<>),
        typeof(IList<>),
        typeof(IReadOnlyCollection<>),
        typeof(IReadOnlyList<>),
        typeof(List<>)
    ];

    private sealed record MappingRegistration(Type SourceType, Type DestinationType, object Configuration);

    private readonly Dictionary<(Type, Type), MappingRegistration> _configurations = new();

    public void CreateMap<TSource, TDestination>()
    {
        Register<TSource, TDestination>(new MapperConfiguration<TSource, TDestination>());
    }

    public void CreateMap<TSource, TDestination>(Action<MapperConfiguration<TSource, TDestination>> configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var config = new MapperConfiguration<TSource, TDestination>();
        configuration(config);
        Register<TSource, TDestination>(config);
    }

    private void Register<TSource, TDestination>(MapperConfiguration<TSource, TDestination> config)
    {
        _configurations[(typeof(TSource), typeof(TDestination))] =
            new MappingRegistration(typeof(TSource), typeof(TDestination), config);
    }

    public TDestination Map<TSource, TDestination>(TSource source)
    {
        if (source is null)
            return default!;

        var destinationType = typeof(TDestination);

        if (IsCollectionType(destinationType))
            return MapCollection<TDestination>(source);

        var destination = CreateInstance(destinationType);

        if (TryGetRegistration(source.GetType(), destinationType, out var registration))
            ApplyCustomMapping(source, destination, registration);
        else
            ApplyAutoMapping(source, destination);

        return (TDestination)destination;
    }

    private bool TryGetRegistration(Type sourceType, Type destinationType, out MappingRegistration registration)
    {
        if (_configurations.TryGetValue((sourceType, destinationType), out registration!))
            return true;

        // Un map registrado para un tipo base o interfaz también aplica a sus derivados.
        foreach (var candidate in _configurations.Values)
        {
            if (candidate.DestinationType == destinationType &&
                candidate.SourceType.IsAssignableFrom(sourceType))
            {
                registration = candidate;
                return true;
            }
        }

        registration = null!;
        return false;
    }

    private void ApplyCustomMapping(object source, object destination, MappingRegistration registration)
    {
        var method = typeof(Mapper)
            .GetMethod(nameof(ApplyMappings), BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException($"No se encontró el método {nameof(ApplyMappings)}.");

        method.MakeGenericMethod(registration.SourceType, registration.DestinationType)
              .Invoke(null, [source, destination, registration.Configuration]);
    }

    private static void ApplyMappings<TSource, TDestination>(
        TSource source, TDestination destination, MapperConfiguration<TSource, TDestination> config)
    {
        foreach (var (propertyName, sourceFunc) in config.GetMappings())
        {
            var destinationProperty = typeof(TDestination).GetProperty(propertyName);
            if (destinationProperty is null || !destinationProperty.CanWrite)
                continue;

            destinationProperty.SetValue(destination, sourceFunc(source));
        }
    }

    private static void ApplyAutoMapping(object source, object destination)
    {
        var sourceProperties = source.GetType().GetProperties();
        var destinationProperties = destination.GetType().GetProperties();

        foreach (var property in sourceProperties)
        {
            if (!property.CanRead)
                continue;

            var destinationProperty = destinationProperties.FirstOrDefault(p =>
                p.Name == property.Name &&
                p.PropertyType.IsAssignableFrom(property.PropertyType));

            if (destinationProperty is null || !destinationProperty.CanWrite)
                continue;

            var value = property.GetValue(source);
            if (value is null)
                continue;

            destinationProperty.SetValue(destination, value);
        }
    }

    private TDestination MapCollection<TDestination>(object source)
    {
        var destinationType = typeof(TDestination);

        if (!TryGetElementTypes(source.GetType(), destinationType,
                out var sourceElementType, out var destinationElementType))
            throw new NotSupportedException($"No se puede mapear {source.GetType()} a {destinationType}.");

        var sourceList = ((IEnumerable)source).Cast<object>().ToList();
        var destinationList = (IList)CreateInstance(typeof(List<>).MakeGenericType(destinationElementType));

        foreach (var item in sourceList)
        {
            if (item is null)
            {
                destinationList.Add(destinationElementType.IsValueType
                    ? CreateInstance(destinationElementType)
                    : null);
                continue;
            }

            destinationList.Add(TryGetRegistration(item.GetType(), destinationElementType, out var registration)
                ? MapWithConfig(item, destinationElementType, registration)
                : MapWithoutConfig(item, destinationElementType));
        }

        if (destinationType.IsArray)
        {
            var array = Array.CreateInstance(destinationElementType, destinationList.Count);
            destinationList.CopyTo(array, 0);
            return (TDestination)(object)array;
        }

        if (destinationType.IsAssignableFrom(typeof(List<>).MakeGenericType(destinationElementType)))
            return (TDestination)destinationList;

        throw new NotSupportedException($"No se puede mapear una colección a {destinationType}.");
    }

    private static bool TryGetElementTypes(Type sourceType, Type destinationType,
        out Type sourceElementType, out Type destinationElementType)
    {
        sourceElementType = GetElementType(sourceType)!;
        destinationElementType = GetElementType(destinationType)!;
        return sourceElementType is not null && destinationElementType is not null;
    }

    private static Type? GetElementType(Type type) => type.IsArray
        ? type.GetElementType()
        : type.IsGenericType
            ? type.GetGenericArguments()[0]
            : null;

    private object MapWithConfig(object item, Type destinationElementType, MappingRegistration registration)
    {
        var destination = CreateInstance(destinationElementType);
        ApplyCustomMapping(item, destination, registration);
        return destination;
    }

    private static object MapWithoutConfig(object item, Type destinationElementType)
    {
        var destination = CreateInstance(destinationElementType);
        ApplyAutoMapping(item, destination);
        return destination;
    }

    private static object CreateInstance(Type type) =>
        Activator.CreateInstance(type)
        ?? throw new InvalidOperationException($"No se pudo crear una instancia de {type}.");

    private static bool IsCollectionType(Type type) =>
        type != typeof(string) &&
        (type.IsArray ||
         (type.IsGenericType && SupportedCollectionDefinitions.Contains(type.GetGenericTypeDefinition())));
}
