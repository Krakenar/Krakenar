using Krakenar.Contracts.Actors;

namespace Krakenar.Contracts.Realms;

public class RealmDto : IAggregateDto
{
  public Guid Id { get; set; }
  public long Version { get; set; }

  public string UniqueSlug { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }
  public string? Url { get; set; }

  // TODO(fpion): Secret + metadata

  // TODO(fpion): UniqueNameSettings
  // TODO(fpion): PasswordSettings
  public bool RequireUniqueEmail { get; set; }
  public bool RequireConfirmedAccount { get; set; }

  public List<CustomAttributeDto> CustomAttributes { get; set; } = [];

  public ActorDto CreatedBy { get; set; } = new();
  public DateTime CreatedOn { get; set; }

  public ActorDto UpdatedBy { get; set; } = new();
  public DateTime UpdatedOn { get; set; }
}
