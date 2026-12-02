using FluentAssertions;
using MediatR;

namespace ShipmentERP.ArchitectureTests;

public class SingleResponsibilityTests
{
    private static readonly System.Reflection.Assembly Application = typeof(ShipmentERP.Application.DependencyInjection).Assembly;

    private static readonly Type[] HandlerInterfaces =
    {
        typeof(IRequestHandler<>),
        typeof(IRequestHandler<,>),
        typeof(INotificationHandler<>)
    };

    [Fact]
    public void Every_handler_class_handles_exactly_one_request_or_event()
    {
        var offenders = Application.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false })
            .Select(t => new
            {
                Type = t,
                Handled = t.GetInterfaces().Count(i => i.IsGenericType && HandlerInterfaces.Contains(i.GetGenericTypeDefinition()))
            })
            .Where(x => x.Handled > 1)
            .Select(x => $"{x.Type.Name} ({x.Handled})")
            .ToList();

        offenders.Should().BeEmpty("each handler has a single responsibility: one command, query or event");
    }
}
