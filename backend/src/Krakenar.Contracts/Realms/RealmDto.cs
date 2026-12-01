using Krakenar.Contracts.Actors;

namespace Krakenar.Contracts.Realms;

public class RealmDto : IAggregate
{
  public Guid Id { get; set; }
  public long Version { get; set; }

  public string UniqueSlug { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }
  public string? Url { get; set; }

  // TODO(fpion): complete

  public ActorDto CreatedBy { get; set; } = new();
  public DateTime CreatedOn { get; set; }

  public ActorDto UpdatedBy { get; set; } = new();
  public DateTime UpdatedOn { get; set; }
}
