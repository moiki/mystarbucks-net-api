namespace Core.MediatOR.Contracts;

public interface IRequestHandler<in TRequest, TResponse>
where TRequest: IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken ct); 
}
