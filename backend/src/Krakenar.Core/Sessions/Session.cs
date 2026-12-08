using Krakenar.Core.Actors;
using Krakenar.Core.Passwords;
using Krakenar.Core.Realms;
using Krakenar.Core.Sessions.Events;
using Krakenar.Core.Users;
using Logitar;

namespace Krakenar.Core.Sessions;

public class Session : AggregateRoot, IEntityProvider
{
  public const string EntityType = "Session";

  public int SessionId { get; private set; }
  public override string EntityId { get; protected set; } = string.Empty;

  public Realm? Realm { get; private set; }
  public int? RealmId { get; private set; }

  public Guid Id { get; private set; }
  public override long Version { get; protected set; }

  public User? User { get; private set; }
  public int UserId { get; private set; }

  public string? SecretHash { get; private set; }
  public bool IsPersistent => SecretHash is not null;

  public string? SignedOutBy { get; private set; }
  public DateTime? SignedOutOn { get; private set; }
  public bool IsActive => !SignedOutOn.HasValue;

  public string? CustomAttributes { get; private set; }

  public override string? CreatedBy { get; protected set; }
  public override DateTime CreatedOn { get; protected set; }

  public override string? UpdatedBy { get; protected set; }
  public override DateTime UpdatedOn { get; protected set; }

  public Session(
    User user,
    Password? secret = null,
    IEnumerable<CustomAttribute>? customAttributes = null,
    Guid? id = null,
    DateTime? createdOn = null,
    ActingParty? party = null)
  {
    Realm = user.Realm;
    RealmId = user.RealmId;

    Id = id ?? Guid.NewGuid();

    User = user;
    UserId = user.UserId;

    SecretHash = secret?.Encode();

    IReadOnlyDictionary<string, string> attributes = CustomAttributesHelper.ToDictionary(customAttributes);
    CustomAttributes = CustomAttributesHelper.Encode(attributes);

    EntityId = GetEntityId().ToString();
    Record(new SessionCreated(user.Id, secret?.Encode(), attributes), createdOn, party);
  }

  private Session()
  {
  }

  public virtual EntityId GetEntityId()
  {
    if (RealmId.HasValue && Realm is null)
    {
      throw new InvalidOperationException("The realm is required.");
    }
    return new EntityId(EntityType, Id, Realm?.Id);
  }

  public virtual void Renew(
    string currentSecret,
    Password newSecret,
    IEnumerable<CustomAttribute>? customAttributes = null,
    DateTime? renewedOn = null,
    ActingParty? party = null)
  {
    if (!IsActive)
    {
      // TODO(fpion): SessionIsNotActiveException
    }
    if (SecretHash is null)
    {
      // TODO(fpion): SessionIsNotPersistentException
    }
    // TODO(fpion): if (!_secret.IsMatch(currentSecret))
    // {
    //   throw new IncorrectSessionSecretException(this, currentSecret);
    // }

    SecretHash = newSecret.Encode();

    IReadOnlyDictionary<string, string> old = CustomAttributesHelper.Decode(CustomAttributes);
    IReadOnlyDictionary<string, string> @new = CustomAttributesHelper.Merge(old, CustomAttributesHelper.ToDictionary(customAttributes));
    CustomAttributes = CustomAttributesHelper.Encode(@new);

    Record(new SessionRenewed(newSecret.Encode(), new Change<IReadOnlyDictionary<string, string>>(old, @new)), renewedOn, party);
  }

  public virtual void SignOut(DateTime? signedOutOn = null, ActingParty? party = null)
  {
    if (IsActive)
    {
      SessionSignedOut @event = new();
      Record(@event, signedOutOn, party);

      SignedOutBy = @event.Subject ?? @event.Principal;
      SignedOutOn = @event.OccurredOn.AsUniversalTime();
    }
  }
}
