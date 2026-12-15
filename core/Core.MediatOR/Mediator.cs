using System.Collections.Concurrent;
using Core.MediatOR.Contracts;
using Core.MediatOR.Internal;

namespace Core.MediatOR;

public sealed class Mediator(IServiceProvider provider) : IMediator
{
    private static readonly ConcurrentDictionary<Type, object> Wrappers = new();

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var wrapper = GetWrapper<TResponse>(request.GetType());

        return wrapper.Handle(request, provider, ct);
    }

    private static RequestHandlerWrapper<TResponse> GetWrapper<TResponse>(Type requestType)
    {
        var wrapper = Wrappers.GetOrAdd(requestType, static type =>
                                        {
                                            var wrapperType = typeof(RequestHandlerWrapper<,>)
                                                .MakeGenericType(type, typeof(TResponse));

                                            return Activator.CreateInstance(wrapperType)!;
                                        });

        return (RequestHandlerWrapper<TResponse>)wrapper;
    }
}
