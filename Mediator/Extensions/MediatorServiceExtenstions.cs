using System.Reflection;
using Mediator.Contracts;
using Mediator.Core;
using Mediator.Notifications;
using Microsoft.Extensions.DependencyInjection;

namespace Mediator.Extensions;

public static class MediatorServiceExtensions
{
    public static IServiceCollection AddSimpleMediator(this IServiceCollection services, Assembly assembly)
    {
        services.AddTransient<IMediator, Core.Mediator>();
        
        Type[] targetInterfaces = 
        [
            typeof(IRequestHandler<,>),
            typeof(IRequestHandler<>),
            typeof(INotificationHandler<>)
        ];
        
        var concreteClasses = assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false });
        
        var handlers = concreteClasses.SelectMany(type => type.GetInterfaces()
            .Where(interfaceType => interfaceType.IsGenericType && targetInterfaces.Contains(interfaceType.GetGenericTypeDefinition()))
            .Select(interfaceType => (Interface: interfaceType, Implementation: type)));

        foreach (var handler in handlers)
        {
            services.AddTransient(handler.Interface, handler.Implementation);
        }

        return services;
    }
}
