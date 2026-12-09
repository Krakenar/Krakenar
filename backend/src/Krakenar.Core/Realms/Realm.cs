using Krakenar.Contracts;
using Krakenar.Core.Actors;
using Krakenar.Core.Encryption;
using Krakenar.Core.Realms.Events;
using Krakenar.Core.Settings;
using Logitar;

namespace Krakenar.Core.Realms;

public sealed class Realm : AggregateRoot, IEntityProvider
{
  public const string EntityType = "Realm";

  public int RealmId { get; private set; }
  public Guid Id { get; private set; }

  public override string EntityId { get; protected set; } = string.Empty;
  public override long Version { get; protected set; }

  public string UniqueSlug { get; private set; } = string.Empty;
  public string? DisplayName { get; private set; }
  public string? Description { get; private set; }
  public string? Url { get; private set; }

  public string EncryptedSecret { get; private set; } = string.Empty;
  public string? SecretChangedBy { get; private set; }
  public DateTime SecretChangedOn { get; private set; }

  public string? AllowedUniqueNameCharacters { get; private set; }
  public int RequiredPasswordLength { get; private set; }
  public int RequiredPasswordUniqueChars { get; private set; }
  public bool PasswordsRequireNonAlphanumeric { get; private set; }
  public bool PasswordsRequireDigit { get; private set; }
  public bool PasswordsRequireLowercase { get; private set; }
  public bool PasswordsRequireUppercase { get; private set; }
  public string PasswordHashingStrategy { get; private set; } = string.Empty;
  public bool RequireUniqueEmail { get; private set; }
  public bool RequireConfirmedAccount { get; private set; }

  public string? CustomAttributes { get; private set; }

  public override string? CreatedBy { get; protected set; }
  public override DateTime CreatedOn { get; protected set; }

  public override string? UpdatedBy { get; protected set; }
  public override DateTime UpdatedOn { get; protected set; }

  public Realm(
    Slug uniqueSlug,
    EncryptedString secret,
    UniqueNameSettings? uniqueNameSettings = null,
    PasswordSettings? passwordSettings = null,
    bool requireUniqueEmail = true,
    bool requireConfirmedAccount = true,
    Guid? id = null,
    DateTime? createdOn = null,
    ActingParty? party = null)
  {
    Id = id ?? Guid.NewGuid();

    UniqueSlug = uniqueSlug.Value;

    EncryptedSecret = secret.Value;

    SetUniqueNameSettings(uniqueNameSettings ?? new());
    SetPasswordSettings(passwordSettings ?? new());
    RequireUniqueEmail = requireUniqueEmail;
    RequireConfirmedAccount = requireConfirmedAccount;

    EntityId = new EntityId(EntityType, Id).ToString();
    RealmCreated @event = new(
      UniqueSlug,
      AllowedUniqueNameCharacters,
      RequiredPasswordLength,
      RequiredPasswordUniqueChars,
      PasswordsRequireNonAlphanumeric,
      PasswordsRequireDigit,
      PasswordsRequireLowercase,
      PasswordsRequireUppercase,
      PasswordHashingStrategy,
      RequireUniqueEmail,
      RequireConfirmedAccount);
    Record(@event, createdOn, party);

    SecretChangedBy = @event.Subject ?? @event.Principal;
    SecretChangedOn = @event.OccurredOn.AsUniversalTime();
  }

  private Realm()
  {
  }

  public EntityId GetEntityId() => Core.EntityId.Parse(EntityId);

  public void SetSecret(EncryptedString secret, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (EncryptedSecret != secret.Value)
    {
      RealmSecretChanged @event = new();
      Record(@event, changedOn, party);

      EncryptedSecret = secret.Value;
      SecretChangedBy = @event.Subject ?? @event.Principal;
      SecretChangedOn = @event.OccurredOn.AsUniversalTime();
    }
  }

  public void SetUniqueSlug(Slug uniqueSlug, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (UniqueSlug != uniqueSlug.Value)
    {
      RealmUniqueSlugChanged @event = new(new Change<string>(UniqueSlug, uniqueSlug.Value));
      Record(@event, changedOn, party);

      UniqueSlug = uniqueSlug.Value;
    }
  }

  public void Update(
    Optional<DisplayName>? displayName,
    Optional<Description>? description,
    Optional<Url>? url,
    UniqueNameSettings? uniqueNameSettings = null,
    PasswordSettings? passwordSettings = null,
    bool? requireUniqueEmail = null,
    bool? requireConfirmedAccount = null,
    IEnumerable<CustomAttribute>? customAttributes = null,
    DateTime? updatedOn = null,
    ActingParty? party = null)
  {
    RealmUpdated @event = new();

    if (displayName is not null && displayName.Value?.Value != DisplayName)
    {
      @event.DisplayName = new Change<string>(DisplayName, displayName.Value?.Value);
      DisplayName = displayName.Value?.Value;
    }

    if (description is not null && description.Value?.Value != Description)
    {
      @event.Description = new Change<string>(Description, description.Value?.Value);
      Description = description.Value?.Value;
    }

    if (url is not null && url.Value?.Value != Url)
    {
      @event.Url = new Change<string>(Url, url.Value?.Value);
      Url = url.Value?.Value;
    }

    if (uniqueNameSettings is not null && uniqueNameSettings.AllowedCharacters != AllowedUniqueNameCharacters)
    {
      @event.AllowedUniqueNameCharacters = new Change<string>(AllowedUniqueNameCharacters, uniqueNameSettings.AllowedCharacters);
      SetUniqueNameSettings(uniqueNameSettings);
    }

    if (passwordSettings is not null && (passwordSettings.RequiredLength != RequiredPasswordLength
      || passwordSettings.RequiredUniqueChars != RequiredPasswordUniqueChars
      || passwordSettings.RequireNonAlphanumeric != PasswordsRequireNonAlphanumeric
      || passwordSettings.RequireDigit != PasswordsRequireDigit
      || passwordSettings.RequireLowercase != PasswordsRequireLowercase
      || passwordSettings.RequireUppercase != PasswordsRequireUppercase
      || passwordSettings.HashingStrategy != PasswordHashingStrategy))
    {
      @event.RequiredPasswordLength = new Change<int>(RequiredPasswordLength, passwordSettings.RequiredLength);
      @event.RequiredPasswordUniqueChars = new Change<int>(RequiredPasswordUniqueChars, passwordSettings.RequiredUniqueChars);
      @event.PasswordsRequireNonAlphanumeric = new Change<bool>(PasswordsRequireNonAlphanumeric, passwordSettings.RequireNonAlphanumeric);
      @event.PasswordsRequireDigit = new Change<bool>(PasswordsRequireDigit, passwordSettings.RequireDigit);
      @event.PasswordsRequireLowercase = new Change<bool>(PasswordsRequireLowercase, passwordSettings.RequireLowercase);
      @event.PasswordsRequireUppercase = new Change<bool>(PasswordsRequireUppercase, passwordSettings.RequireUppercase);
      @event.PasswordHashingStrategy = new Change<string>(PasswordHashingStrategy, passwordSettings.HashingStrategy);
      SetPasswordSettings(passwordSettings);
    }

    if (requireUniqueEmail.HasValue && requireUniqueEmail.Value != RequireUniqueEmail)
    {
      @event.RequireUniqueEmail = new Change<bool>(RequireUniqueEmail, requireUniqueEmail.Value);
      RequireUniqueEmail = requireUniqueEmail.Value;
    }

    if (requireConfirmedAccount.HasValue && requireConfirmedAccount.Value != RequireConfirmedAccount)
    {
      @event.RequireConfirmedAccount = new Change<bool>(RequireConfirmedAccount, requireConfirmedAccount.Value);
      RequireConfirmedAccount = requireConfirmedAccount.Value;
    }

    if (customAttributes is not null)
    {
      IReadOnlyDictionary<string, string> old = CustomAttributesHelper.Decode(CustomAttributes);
      IReadOnlyDictionary<string, string> @new = CustomAttributesHelper.ToDictionary(customAttributes);
      if (!CustomAttributesHelper.AreEqual(old, @new))
      {
        @event.CustomAttributes = new Change<IReadOnlyDictionary<string, string>>(old, @new);
        CustomAttributes = CustomAttributesHelper.Encode(@new);
      }
    }

    if (@event.HasChanges)
    {
      Record(@event, updatedOn, party);
    }
  }

  private void SetPasswordSettings(PasswordSettings settings)
  {
    RequiredPasswordLength = settings.RequiredLength;
    RequiredPasswordUniqueChars = settings.RequiredUniqueChars;
    PasswordsRequireNonAlphanumeric = settings.RequireNonAlphanumeric;
    PasswordsRequireDigit = settings.RequireDigit;
    PasswordsRequireLowercase = settings.RequireLowercase;
    PasswordsRequireUppercase = settings.RequireUppercase;
    PasswordHashingStrategy = settings.HashingStrategy;
  }

  private void SetUniqueNameSettings(UniqueNameSettings settings)
  {
    AllowedUniqueNameCharacters = settings.AllowedCharacters;
  }

  public override bool Equals(object? obj) => obj is Realm realm && realm.Id == Id;
  public override int GetHashCode() => Id.GetHashCode();
  public override string ToString() => $"{DisplayName ?? UniqueSlug} | {base.ToString()} (Id={Id})";
}
