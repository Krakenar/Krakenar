namespace Krakenar.Core.Realms.Events;

public sealed class RealmUpdated : HistoryEvent
{
  public Change<string>? DisplayName { get; set; }
  public Change<string>? Description { get; set; }
  public Change<string>? Url { get; set; }

  public Change<string>? AllowedUniqueNameCharacters { get; set; }

  public Change<int>? RequiredPasswordLength { get; set; }
  public Change<int>? RequiredPasswordUniqueChars { get; set; }
  public Change<bool>? PasswordsRequireNonAlphanumeric { get; set; }
  public Change<bool>? PasswordsRequireDigit { get; set; }
  public Change<bool>? PasswordsRequireLowercase { get; set; }
  public Change<bool>? PasswordsRequireUppercase { get; set; }
  public Change<string>? PasswordHashingStrategy { get; set; }

  public Change<bool>? RequireUniqueEmail { get; set; }
  public Change<bool>? RequireConfirmedAccount { get; set; }

  public Change<IReadOnlyDictionary<string, string>>? CustomAttributes { get; set; }

  [JsonIgnore]
  public bool HasChanges => DisplayName is not null || Description is not null || Url is not null
    || AllowedUniqueNameCharacters is not null
    || RequiredPasswordLength is not null || RequiredPasswordUniqueChars is not null || PasswordsRequireNonAlphanumeric is not null
    || PasswordsRequireDigit is not null || PasswordsRequireLowercase is not null || PasswordsRequireUppercase is not null
    || PasswordHashingStrategy is not null
    || RequireUniqueEmail is not null || RequireConfirmedAccount is not null
    || CustomAttributes is not null;
}
