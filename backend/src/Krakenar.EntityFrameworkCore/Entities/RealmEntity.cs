using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Realms.Events;
using Krakenar.Core.Settings;
using Krakenar.EntityFrameworkCore.Projectors;
using Krakenar.EntityFrameworkCore.Serializers;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class RealmEntity : AggregateEntity
{
  public int RealmId { get; private set; }
  public Guid Id { get; private set; }

  public string UniqueSlug { get; private set; } = string.Empty;
  public string? DisplayName { get; private set; }
  public string? Description { get; private set; }
  public string? Url { get; private set; }

  public string SigningKey { get; private set; } = string.Empty;
  public string? SigningKeyChangedBy { get; private set; }
  public DateTime SigningKeyChangedOn { get; private set; }

  public string? AllowedUniqueNameCharacters { get; private set; }
  public int RequiredPasswordLength { get; private set; }
  public int RequiredPasswordUniqueChars { get; private set; }
  public bool PasswordsRequireNonAlphanumeric { get; private set; }
  public bool PasswordsRequireLowercase { get; private set; }
  public bool PasswordsRequireUppercase { get; private set; }
  public bool PasswordsRequireDigit { get; private set; }
  public string PasswordHashingStrategy { get; private set; } = string.Empty;
  public bool RequireUniqueEmail { get; private set; }
  public bool RequireConfirmedAccount { get; private set; }

  public string? CustomAttributes { get; private set; }

  public RealmEntity(RealmId realmId, RealmCreated @event) : base(realmId.StreamId, @event)
  {
    Id = realmId.ToGuid();

    UniqueSlug = @event.UniqueSlug.Value;

    SigningKey = @event.SigningKey.Value;
    SigningKeyChangedBy = @event.GetActorId();
    SigningKeyChangedOn = @event.OccurredOn.AsUniversalTime();

    SetUniqueNameSettings(@event.UniqueNameSetings);
    SetPasswordSettings(@event.PasswordSettings);
    RequireUniqueEmail = @event.RequireUniqueEmail;
    RequireConfirmedAccount = @event.RequireConfirmedAccount;
  }

  private RealmEntity() : base()
  {
  }

  public void Apply(RealmSigningKeyRotated @event)
  {
    base.Apply(@event);

    SigningKey = @event.SigningKey.Value;
    SigningKeyChangedBy = @event.GetActorId();
    SigningKeyChangedOn = @event.OccurredOn.AsUniversalTime();
  }

  public void Apply(RealmUniqueSlugChanged @event)
  {
    base.Apply(@event);

    UniqueSlug = @event.UniqueSlug.Value;
  }

  public void Apply(RealmUpdated @event)
  {
    base.Apply(@event);

    if (@event.DisplayName is not null)
    {
      DisplayName = @event.DisplayName.Value?.Value;
    }
    if (@event.Description is not null)
    {
      Description = @event.Description.Value?.Value;
    }
    if (@event.Url is not null)
    {
      Url = @event.Url.Value?.Value;
    }

    if (@event.UniqueNameSettings is not null)
    {
      SetUniqueNameSettings(@event.UniqueNameSettings);
    }
    if (@event.PasswordSettings is not null)
    {
      SetPasswordSettings(@event.PasswordSettings);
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
      CustomAttributes = CustomAttributesSerializer.Serialize(@event.CustomAttributes);
    }
  }

  public override IReadOnlyCollection<ActorId> GetActorIds()
  {
    HashSet<ActorId> actorIds = new(base.GetActorIds());
    if (SigningKeyChangedBy is not null)
    {
      actorIds.Add(new ActorId(SigningKeyChangedBy));
    }
    return actorIds;
  }

  private void SetUniqueNameSettings(UniqueNameSettings uniqueName)
  {
    AllowedUniqueNameCharacters = uniqueName.AllowedCharacters;
  }

  private void SetPasswordSettings(PasswordSettings password)
  {
    RequiredPasswordLength = password.RequiredLength;
    RequiredPasswordUniqueChars = password.RequiredUniqueChars;
    PasswordsRequireNonAlphanumeric = password.RequireNonAlphanumeric;
    PasswordsRequireLowercase = password.RequireLowercase;
    PasswordsRequireUppercase = password.RequireUppercase;
    PasswordsRequireDigit = password.RequireDigit;
    PasswordHashingStrategy = password.HashingStrategy;
  }

  public override string ToString() => $"{DisplayName ?? UniqueSlug} | {base.ToString()}";
}
