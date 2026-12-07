using Krakenar.Contracts.Actors;

namespace Krakenar.Contracts;

public interface IAggregateDto
{
  Guid Id { get; }
  long Version { get; }

  ActorDto CreatedBy { get; }
  DateTime CreatedOn { get; }

  ActorDto UpdatedBy { get; }
  DateTime UpdatedOn { get; }
}
