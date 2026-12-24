using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Realms;

namespace Krakenar.Contracts.Contents;

public class ContentTypeDto : IAggregateDto
{
  public Guid Id { get; set; }
  public long Version { get; set; }

  public RealmDto? Realm { get; set; }

  public bool IsInvariant { get; set; }

  public string UniqueName { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }

  public int FieldCount { get; set; }
  public List<FieldDefinitionDto> Fields { get; set; } = [];

  public ActorDto CreatedBy { get; set; } = new();
  public DateTime CreatedOn { get; set; }

  public ActorDto UpdatedBy { get; set; } = new();
  public DateTime UpdatedOn { get; set; }

  public override bool Equals(object? obj) => obj is ContentTypeDto contentType && contentType.Realm?.Id == Realm?.Id && contentType.Id == Id;
  public override int GetHashCode() => HashCode.Combine(Realm?.Id, Id);
  public override string ToString() => $"{DisplayName ?? UniqueName} | {base.ToString()} (Id={Id})";
}
