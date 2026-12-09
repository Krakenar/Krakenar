namespace Krakenar.Core.Realms.Events;

public sealed class RealmCreated : HistoryEvent
{
  public string UniqueSlug { get; }
  public string? AllowedUniqueNameCharacters { get; }
  public int RequiredPasswordLength { get; }
  public int RequiredPasswordUniqueChars { get; }
  public bool PasswordsRequireNonAlphanumeric { get; }
  public bool PasswordsRequireLowercase { get; }
  public bool PasswordsRequireUppercase { get; }
  public bool PasswordsRequireDigit { get; }
  public string PasswordHashingStrategy { get; }
  public bool RequireUniqueEmail { get; }
  public bool RequireConfirmedAccount { get; }

  public RealmCreated(
    string uniqueSlug,
    string? allowedUniqueNameCharacters,
    int requiredPasswordLength,
    int requiredPasswordUniqueChars,
    bool passwordsRequireNonAlphanumeric,
    bool passwordsRequireDigit,
    bool passwordsRequireLowercase,
    bool passwordsRequireUppercase,
    string passwordHashingStrategy,
    bool requireUniqueEmail,
    bool requireConfirmedAccount)
  {
    UniqueSlug = uniqueSlug;
    AllowedUniqueNameCharacters = allowedUniqueNameCharacters;
    RequiredPasswordLength = requiredPasswordLength;
    RequiredPasswordUniqueChars = requiredPasswordUniqueChars;
    PasswordsRequireNonAlphanumeric = passwordsRequireNonAlphanumeric;
    PasswordsRequireDigit = passwordsRequireDigit;
    PasswordsRequireLowercase = passwordsRequireLowercase;
    PasswordsRequireUppercase = passwordsRequireUppercase;
    PasswordHashingStrategy = passwordHashingStrategy;
    RequireUniqueEmail = requireUniqueEmail;
    RequireConfirmedAccount = requireConfirmedAccount;
  }
}
