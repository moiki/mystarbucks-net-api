namespace Core.MediatOR.Contracts;

public interface IPipelineBehavior<TRequest, TResponse>
where TRequest: IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken ct, RequestHandlerDelegate<TResponse> next); 
}

public delegate Task<TResponse> RequestHandlerDelegate<TResponse>(CancellationToken t = default(CancellationToken));
