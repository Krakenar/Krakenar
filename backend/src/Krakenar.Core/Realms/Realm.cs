using Krakenar.Contracts;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms.Events;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;

namespace Krakenar.Core.Realms;

public sealed class Realm : AggregateRoot, IEntityProvider
{
  public const string EntityType = "Realm";

  public new RealmId Id => new(base.Id);
  public StreamId StreamId => Id.StreamId;

  private Slug? _uniqueSlug = null;
  public Slug UniqueSlug => _uniqueSlug ?? throw new InvalidOperationException("The realm has not been initialized.");
  public DisplayName? DisplayName { get; private set; }
  public Description? Description { get; private set; }
  public Url? Url { get; private set; }

  private SigningKey? _signingKey = null;
  public SigningKey SigningKey => _signingKey ?? throw new InvalidOperationException("The realm has not been initialized.");

  private UniqueNameSettings? _uniqueNameSettings = null;
  public UniqueNameSettings UniqueNameSettings => _uniqueNameSettings ?? throw new InvalidOperationException("The realm has not been initialized.");
  private PasswordSettings? _passwordSettings = null;
  public PasswordSettings PasswordSettings => _passwordSettings ?? throw new InvalidOperationException("The realm has not been initialized.");
  public bool RequireUniqueEmail { get; private set; }
  public bool RequireConfirmedAccount { get; private set; }

  private readonly Dictionary<Identifier, CustomAttributeValue> _customAttributes = [];
  public IReadOnlyDictionary<Identifier, CustomAttributeValue> CustomAttributes => _customAttributes.AsReadOnly();

  public Realm() : base()
  {
  }

  public Realm(
    RealmId realmId,
    Slug uniqueSlug,
    SigningKey signingKey,
    UniqueNameSettings? uniqueNameSettings = null,
    PasswordSettings? passwordSettings = null,
    bool requireUniqueEmail = true,
    bool requireConfirmedAccount = true,
    DateTime? createdOn = null,
    ActingParty? party = null) : base(realmId.StreamId)
  {
    Raise(
      new RealmCreated(uniqueSlug, signingKey, uniqueNameSettings ?? new(), passwordSettings ?? new(), requireUniqueEmail, requireConfirmedAccount),
      createdOn,
      party);
  }
  private void Handle(RealmCreated @event)
  {
    _uniqueSlug = @event.UniqueSlug;

    _signingKey = @event.SigningKey;

    _uniqueNameSettings = @event.UniqueNameSetings;
    _passwordSettings = @event.PasswordSettings;
    RequireUniqueEmail = @event.RequireUniqueEmail;
    RequireConfirmedAccount = @event.RequireConfirmedAccount;
  }

  public void Delete(DateTime? deletedOn = null, ActingParty? party = null)
  {
    if (!IsDeleted)
    {
      Raise(new RealmDeleted(), deletedOn, party);
    }
  }

  public EntityKey GetEntityKey() => new(EntityType, Id.ToGuid());

  public void RotateSigningKey(SigningKey signingKey, DateTime? rotatedOn = null, ActingParty? party = null)
  {
    if (!Equals(SigningKey, signingKey))
    {
      Raise(new RealmSigningKeyRotated(signingKey), rotatedOn, party);
    }
  }
  private void Handle(RealmSigningKeyRotated @event)
  {
    _signingKey = @event.SigningKey;
  }

  public void SetUniqueSlug(Slug uniqueSlug, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (!Equals(UniqueSlug, uniqueSlug))
    {
      Raise(new RealmUniqueSlugChanged(uniqueSlug), changedOn, party);
    }
  }
  private void Handle(RealmUniqueSlugChanged @event)
  {
    _uniqueSlug = @event.UniqueSlug;
  }

  public void Update(
    Optional<DisplayName>? displayName,
    Optional<Description>? description,
    Optional<Url>? url,
    UniqueNameSettings? uniqueNameSettings,
    PasswordSettings? passwordSettings,
    bool? requireUniqueEmail,
    bool? requireConfirmedAccount,
    IReadOnlyDictionary<Identifier, CustomAttributeValue>? customAttributes,
    DateTime? updatedOn = null,
    ActingParty? party = null)
  {
    RealmUpdated @event = new(
      displayName is null || Equals(DisplayName, displayName.Value) ? null : displayName,
      description is null || Equals(Description, description.Value) ? null : description,
      url is null || Equals(Url, url.Value) ? null : url,
      Equals(UniqueNameSettings, uniqueNameSettings) ? null : uniqueNameSettings,
      Equals(PasswordSettings, passwordSettings) ? null : passwordSettings,
      Equals(RequireUniqueEmail, requireUniqueEmail) ? null : requireUniqueEmail,
      Equals(RequireConfirmedAccount, requireConfirmedAccount) ? null : requireConfirmedAccount,
      customAttributes is null || CustomAttributesHelper.AreEqual(CustomAttributes, customAttributes) ? null : customAttributes);

    if (@event.HasChanges)
    {
      Raise(@event, updatedOn, party);
    }
  }
  private void Handle(RealmUpdated @event)
  {
    if (@event.DisplayName is not null)
    {
      DisplayName = @event.DisplayName.Value;
    }
    if (@event.Description is not null)
    {
      Description = @event.Description.Value;
    }
    if (@event.Url is not null)
    {
      Url = @event.Url.Value;
    }

    if (@event.UniqueNameSettings is not null)
    {
      _uniqueNameSettings = @event.UniqueNameSettings;
    }
    if (@event.PasswordSettings is not null)
    {
      _passwordSettings = @event.PasswordSettings;
    }
    if (@event.RequireUniqueEmail.HasValue)
    {
      RequireUniqueEmail = @event.RequireUniqueEmail.Value;
    }
    if (@event.RequireConfirmedAccount.HasValue)
    {
      RequireConfirmedAccount = @event.RequireConfirmedAccount.Value;
    }

    if (@event.CustomAttributes is not null)
    {
      _customAttributes.Clear();
      foreach (KeyValuePair<Identifier, CustomAttributeValue> customAttribute in @event.CustomAttributes)
      {
        _customAttributes[customAttribute.Key] = customAttribute.Value;
      }
    }
  }

  public override string ToString() => $"{DisplayName?.Value ?? UniqueSlug.Value} | {base.ToString()}";
}
