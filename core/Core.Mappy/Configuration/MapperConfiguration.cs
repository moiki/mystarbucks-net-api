using System.Linq.Expressions;

namespace Core.Mappy.Configuration;

public class MapperConfiguration<TSource, TDestination>
{
    private readonly Dictionary<string, Func<TSource, object>> _mappings = new();

    internal IReadOnlyDictionary<string, Func<TSource, object>> GetMappings() => _mappings;

    public MapperConfiguration<TSource, TDestination> ForMember(
        string propertyName, Func<TSource, object> mapFrom)
    {
        ArgumentNullException.ThrowIfNull(propertyName);
        ArgumentNullException.ThrowIfNull(mapFrom);

        _mappings[propertyName] = mapFrom;
        return this;
    }

    public void Map<TProperty>(
        Expression<Func<TSource, TProperty>> sourceProperty,
        Expression<Func<TDestination, TProperty>> destinationProperty)
    {
        ArgumentNullException.ThrowIfNull(sourceProperty);
        ArgumentNullException.ThrowIfNull(destinationProperty);

        var memberName = GetMemberName(destinationProperty);
        var compiledSource = sourceProperty.Compile();
        _mappings[memberName] = source => compiledSource(source)!;
    }

    private static string GetMemberName<T, TProperty>(Expression<Func<T, TProperty>> expression)
    {
        var body = expression.Body;
        if (body is UnaryExpression unaryExpression)
        {
            body = unaryExpression.Operand;
        }

        if (body is MemberExpression memberExpression)
        {
            return memberExpression.Member.Name;
        }

        throw new ArgumentException("Expression must be a member access expression.", nameof(expression));
    }
}
