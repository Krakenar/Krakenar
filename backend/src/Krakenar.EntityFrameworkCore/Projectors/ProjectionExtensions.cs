using Krakenar.Core;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal static class ProjectionExtensions
{
  public static string? GetActorId(this DomainEvent @event) => @event.Subject?.Value ?? @event.Principal?.Value;
}
