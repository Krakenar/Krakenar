using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Roles;

namespace Krakenar.Contracts.ApiKeys;

public class ApiKeyDto : IAggregateDto
{
  public Guid Id { get; set; }
  public long Version { get; set; }

  public RealmDto? Realm { get; set; }

  public string? XApiKey { get; set; }

  public string DisplayName { get; set; } = string.Empty;
  public string? Description { get; set; }

  public DateTime? ExpiresOn { get; set; }

  public DateTime? AuthenticatedOn { get; set; }

  public Dictionary<string, string> CustomAttributes { get; set; } = [];
  public List<RoleDto> Roles { get; set; } = [];

  public ActorDto CreatedBy { get; set; } = new();
  public DateTime CreatedOn { get; set; }

  public ActorDto UpdatedBy { get; set; } = new();
  public DateTime UpdatedOn { get; set; }

  public override bool Equals(object? obj) => obj is ApiKeyDto apiKey && apiKey.Realm?.Id == Realm?.Id && apiKey.Id == Id;
  public override int GetHashCode() => HashCode.Combine(Realm?.Id, Id);
  public override string ToString() => $"{DisplayName} | {base.ToString()} (Id={Id})";
}
