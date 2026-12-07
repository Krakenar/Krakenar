using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Realms;

namespace Krakenar.Contracts.Roles;

public class RoleDto : IAggregateDto
{
  public Guid Id { get; set; }
  public long Version { get; set; }

  public RealmDto? Realm { get; set; }

  public string UniqueName { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }

  public List<CustomAttributeDto> CustomAttributes { get; set; } = [];

  public ActorDto CreatedBy { get; set; } = new();
  public DateTime CreatedOn { get; set; }

  public ActorDto UpdatedBy { get; set; } = new();
  public DateTime UpdatedOn { get; set; }

  public override bool Equals(object? obj) => obj is RoleDto role
    && role.Realm?.Id == Realm?.Id
    && role.Id == Id;
  public override int GetHashCode() => HashCode.Combine(Realm?.Id, Id);
  public override string ToString() => $"{DisplayName ?? UniqueName} | {base.ToString()} (Id={Id})";
}
