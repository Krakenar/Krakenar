using Krakenar.Contracts.Actors;

namespace Krakenar.Contracts;

public interface IAggregateDto
{
  Guid Id { get; set; }
  long Version { get; set; }

  ActorDto CreatedBy { get; set; }
  DateTime CreatedOn { get; set; }

  ActorDto UpdatedBy { get; set; }
  DateTime UpdatedOn { get; set; }
}
