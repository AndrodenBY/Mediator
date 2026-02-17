using Mediator.Contracts;
using Mediator.Notifications;
using Microsoft.Extensions.DependencyInjection;

namespace Mediator.Core;

public class Mediator(IServiceProvider serviceProvider) : IMediator
{
    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        
        var requestType = request.GetType();
        
        var handlerDelegate = CreateHandler(request, requestType, cancellationToken);
        
        var pipeline = BuildPipeline(request, requestType, handlerDelegate, cancellationToken);
        
        return pipeline();
    }
    
    public Task Send(IRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        
        var requestType = request.GetType();
        
        var handlerDelegate = CreateVoidHandler(request, requestType, cancellationToken);
        
        var pipeline = BuildVoidPipeline(request, requestType, handlerDelegate, cancellationToken);
        
        return pipeline();
    }
    
    public Task Publish(INotification notification, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        
        var notificationType = notification.GetType();
        var handlerType = typeof(INotificationHandler<>).MakeGenericType(notificationType);
        
        var handlers = serviceProvider.GetServices(handlerType);
        
        var tasks = handlers.Select(handler => 
        {
            var method = handlerType.GetMethod("Handle") 
                         ?? throw new InvalidOperationException($"Handle method not found on handler for {notificationType.Name}");
            
            return (Task)method.Invoke(handler, [notification, cancellationToken])!;
        });
        
        return Task.WhenAll(tasks);
    }
    
    private MediatorRequestHandler<TResponse> CreateHandler<TResponse>(
        IRequest<TResponse> request, Type requestType, CancellationToken cancellationToken)
    {
        var handlerType = typeof(IRequestHandler<,>).MakeGenericType(requestType, typeof(TResponse));
        
        var handler = serviceProvider.GetService(handlerType) 
                      ?? throw new InvalidOperationException($"No handler registered for {requestType.Name}");
        
        var handlerMethod = handlerType.GetMethod("Handle")!;
        
        return () => (Task<TResponse>)handlerMethod.Invoke(handler, [request, cancellationToken])!;
    }
    
    private MediatorRequestHandler<TResponse> BuildPipeline<TResponse>(
        IRequest<TResponse> request, Type requestType, MediatorRequestHandler<TResponse> innerHandler, CancellationToken cancellationToken)
    {
        var behaviorType = typeof(IPipelineBehavior<,>).MakeGenericType(requestType, typeof(TResponse));
        var behaviors = serviceProvider.GetServices(behaviorType).ToArray();
        
        var pipeline = innerHandler;
        
        foreach (var behavior in behaviors.Reverse())
        {
            var currentNext = pipeline;
            var behaviorMethod = behaviorType.GetMethod("Handle")!;
            
            pipeline = () => (Task<TResponse>)behaviorMethod.Invoke(behavior, [request, currentNext, cancellationToken])!;
        }
        
        return pipeline;
    }
    
    private MediatorVoidRequestHandler CreateVoidHandler(
        IRequest request, Type requestType, CancellationToken cancellationToken)
    {
        var handlerType = typeof(IRequestHandler<>).MakeGenericType(requestType);
        
        var handler = serviceProvider.GetService(handlerType) 
                      ?? throw new InvalidOperationException($"No void handler registered for {requestType.Name}");
        
        var handlerMethod = handlerType.GetMethod("Handle")!;
        
        return () => (Task)handlerMethod.Invoke(handler, [request, cancellationToken])!;
    }

    
    private MediatorVoidRequestHandler BuildVoidPipeline(
        IRequest request, Type requestType, MediatorVoidRequestHandler innerHandler, CancellationToken cancellationToken)
    {
        var behaviorType = typeof(IPipelineBehavior<>).MakeGenericType(requestType);
        var behaviors = serviceProvider.GetServices(behaviorType).ToArray();
        
        var pipeline = innerHandler;
        
        foreach (var behavior in behaviors.Reverse())
        {
            var currentNext = pipeline;
            var behaviorMethod = behaviorType.GetMethod("Handle")!;
            
            pipeline = () => (Task)behaviorMethod.Invoke(behavior, [request, currentNext, cancellationToken])!;
        }
        
        return pipeline;
    }
}
