using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Localization;

namespace Krakenar.Contracts.Contents;

public record PublishedContentLocaleDto
{
  public PublishedContentDto? Content { get; set; }
  public PublishedLanguageDto? Language { get; set; }

  public string UniqueName { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }

  public Dictionary<Guid, string> FieldValues { get; set; } = [];

  public long Version { get; set; }
  public ActorDto PublishedBy { get; set; } = new();
  public DateTime PublishedOn { get; set; }

  public override string ToString() => $"{DisplayName ?? UniqueName}";
}
