using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Realms;

namespace Krakenar.Contracts.Contents;

public class ContentDto : IAggregateDto
{
  public Guid Id { get; set; }
  public long Version { get; set; }

  public RealmDto? Realm { get; set; }

  public ContentTypeDto ContentType { get; set; } = new();

  public ContentLocaleDto Invariant { get; set; } = new();
  public List<ContentLocaleDto> Locales { get; set; } = [];

  public ActorDto CreatedBy { get; set; } = new();
  public DateTime CreatedOn { get; set; }

  public ActorDto UpdatedBy { get; set; } = new();
  public DateTime UpdatedOn { get; set; }

  public override bool Equals(object? obj) => obj is ContentDto content && content.Realm?.Id == Realm?.Id && content.Id == Id;
  public override int GetHashCode() => HashCode.Combine(Realm?.Id, Id);
  public override string ToString() => $"{Invariant.DisplayName ?? Invariant.UniqueName} | {base.ToString()} (Id={Id})";
}
