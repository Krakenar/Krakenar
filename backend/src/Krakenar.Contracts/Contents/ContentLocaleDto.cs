using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Localization;

namespace Krakenar.Contracts.Contents;

public class ContentLocaleDto
{
  public ContentDto? Content { get; set; }
  public LanguageDto? Language { get; set; }

  public string UniqueName { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }

  public Dictionary<Guid, string> FieldValues { get; set; } = [];

  public long Version { get; set; }

  public ActorDto CreatedBy { get; set; } = new();
  public DateTime CreatedOn { get; set; }

  public ActorDto UpdatedBy { get; set; } = new();
  public DateTime UpdatedOn { get; set; }

  public bool IsPublished { get; set; }
  public long? PublishedVersion { get; set; }
  public ActorDto? PublishedBy { get; set; }
  public DateTime? PublishedOn { get; set; }

  public override bool Equals(object? obj) => obj is ContentLocaleDto locale
    && locale.Content?.Id == Content?.Id
    && locale.Language?.Id == Language?.Id;
  public override int GetHashCode() => HashCode.Combine(Content?.Id, Language?.Id);
  public override string ToString() => $"{DisplayName ?? UniqueName} | {base.ToString()}";
}
