using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Settings;

namespace Krakenar.Contracts.Realms;

public class RealmDto : IAggregateDto
{
  public Guid Id { get; set; }
  public long Version { get; set; }

  public string UniqueSlug { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }
  public string? Url { get; set; }

  public ActorDto SigningKeyChangedBy { get; set; } = new();
  public DateTime SigningKeyChangedOn { get; set; }

  public UniqueNameSettingsDto UniqueNameSettings { get; set; } = new();
  public PasswordSettingsDto PasswordSettings { get; set; } = new();
  public bool RequireUniqueEmail { get; set; }
  public bool RequireConfirmedAccount { get; set; }

  public Dictionary<string, string> CustomAttributes { get; set; } = [];

  public ActorDto CreatedBy { get; set; } = new();
  public DateTime CreatedOn { get; set; }

  public ActorDto UpdatedBy { get; set; } = new();
  public DateTime UpdatedOn { get; set; }

  public override bool Equals(object? obj) => obj is RealmDto realm && realm.Id == Id;
  public override int GetHashCode() => Id.GetHashCode();
  public override string ToString() => $"{DisplayName ?? UniqueSlug} | {base.ToString()} (Id={Id})";
}
