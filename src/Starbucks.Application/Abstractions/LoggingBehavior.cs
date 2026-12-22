using Core.MediatOR.Contracts;
using Microsoft.Extensions.Logging;

namespace Starbucks.Application.Abstractions;

public class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> _logger) : IPipelineBehavior<TRequest, TResponse>
where TRequest: IRequest<TResponse>
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> logger = _logger;

    public async Task<TResponse> Handle(TRequest request, CancellationToken ct, RequestHandlerDelegate<TResponse> next)
    {
        var name = typeof(TRequest).Name;

        logger.LogInformation("Handling {Request}", name);

        var response = await next(ct);

        logger.LogInformation("Handled {Request}", name);

        return response; 
    }
}
