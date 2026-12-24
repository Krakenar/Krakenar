using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Realms;

namespace Krakenar.Contracts.Localization;

public class LanguageDto : IAggregateDto
{
  public Guid Id { get; set; }
  public long Version { get; set; }

  public RealmDto? Realm { get; set; }

  public bool IsDefault { get; set; }
  public LocaleDto Locale { get; set; } = new();

  public ActorDto CreatedBy { get; set; } = new();
  public DateTime CreatedOn { get; set; }

  public ActorDto UpdatedBy { get; set; } = new();
  public DateTime UpdatedOn { get; set; }

  public Dictionary<string, string> Translations { get; set; } = [];

  public override bool Equals(object? obj) => obj is LanguageDto language && language.Realm?.Id == Realm?.Id && language.Id == Id;
  public override int GetHashCode() => HashCode.Combine(Realm?.Id, Id);
  public override string ToString() => $"{Locale.DisplayName} ({Locale.Code}) | {base.ToString()} (Id={Id})";
}
