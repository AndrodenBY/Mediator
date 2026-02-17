namespace Mediator.Contracts;

public delegate Task MediatorVoidRequestHandler();

public delegate Task<TResponse> MediatorRequestHandler<TResponse>();
