using Krakenar.Core;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal abstract class EventNotSupportedException : Exception
{
  protected EventNotSupportedException(Type projectionType, DomainEvent @event)
    : base("The specified event type is not supported on the specified projection type.")
  {
    Data["ProjectionType"] = projectionType.GetNamespaceQualifiedName();
    Data["EventType"] = @event.GetType().GetNamespaceQualifiedName();
  }
}

internal sealed class EventNotSupportedException<T> : EventNotSupportedException
{
  public EventNotSupportedException(DomainEvent @event) : base(typeof(T), @event)
  {
  }
}
