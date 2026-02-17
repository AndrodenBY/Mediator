namespace Mediator.Contracts;

public interface IPipelineBehavior<in TRequest, TResponse>
{
    Task<TResponse> Handle(TRequest request, MediatorRequestHandler<TResponse> next, CancellationToken cancellationToken);
}

public interface IPipelineBehavior<in TRequest> where TRequest : IRequest
{
    Task Handle(TRequest request, MediatorVoidRequestHandler next, CancellationToken cancellationToken);
}
