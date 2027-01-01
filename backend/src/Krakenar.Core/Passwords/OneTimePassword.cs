using Krakenar.Core.Actors;
using Krakenar.Core.Passwords.Events;
using Krakenar.Core.Realms;
using Krakenar.Core.Users;
using Logitar;

namespace Krakenar.Core.Passwords;

public sealed class OneTimePassword : AggregateRoot, IEntityProvider
{
  public const string EntityType = "OneTimePassword";

  public new OneTimePasswordId Id => new(base.Id);
  public StreamId StreamId => Id.StreamId;
  public RealmId? RealmId => Id.RealmId;
  public Guid EntityId => Id.EntityId;

  private string? _passwordHash;
  public string PasswordHash => _passwordHash ?? throw new InvalidOperationException("The One-Time Password (OTP) has not been initialized.");

  public UserId? UserId { get; private set; }

  public DateTime? ExpiresOn { get; private set; }
  public int? MaximumAttempts { get; private set; }

  public int AttemptCount { get; private set; }
  public bool HasReachedMaximumAttempts => MaximumAttempts.HasValue && MaximumAttempts.Value <= AttemptCount;
  public bool HasValidationSucceeded { get; private set; }

  private readonly Dictionary<Identifier, CustomAttributeValue> _customAttributes = [];
  public IReadOnlyDictionary<Identifier, CustomAttributeValue> CustomAttributes => _customAttributes.AsReadOnly();

  public OneTimePassword() : base()
  {
  }

  public OneTimePassword(
    OneTimePasswordId id,
    Password password,
    User? user = null,
    DateTime? expiresOn = null,
    int? maximumAttempts = null,
    IReadOnlyDictionary<Identifier, CustomAttributeValue>? customAttributes = null,
    DateTime? createdOn = null,
    ActingParty? party = null) : base(id.StreamId)
  {
    if (user is not null)
    {
      RealmMismatchException.ThrowIfMismatch(this, user);
    }
    expiresOn = expiresOn?.AsUniversalTime();
    if (expiresOn.HasValue && expiresOn.Value <= DateTime.UtcNow)
    {
      throw new ArgumentOutOfRangeException(nameof(expiresOn), "The expiration date and time must be set in the future.");
    }
    if (maximumAttempts.HasValue && maximumAttempts.Value < 1)
    {
      throw new ArgumentOutOfRangeException(nameof(maximumAttempts), "There should be at least one attempt to validate the One-Time Password (OTP).");
    }

    Raise(new OneTimePasswordCreated(password.Encode(), user?.Id, expiresOn, maximumAttempts, customAttributes), createdOn, party);
  }
  private void Handle(OneTimePasswordCreated @event)
  {
    _passwordHash = @event.PasswordHash;

    UserId = @event.UserId;

    ExpiresOn = @event.ExpiresOn?.AsUniversalTime();
    MaximumAttempts = @event.MaximumAttempts;

    if (@event.CustomAttributes is not null)
    {
      foreach (KeyValuePair<Identifier, CustomAttributeValue> customAttribute in @event.CustomAttributes)
      {
        _customAttributes[customAttribute.Key] = customAttribute.Value;
      }
    }
  }

  public void Delete(DateTime? deletedOn = null, ActingParty? party = null)
  {
    if (!IsDeleted)
    {
      Raise(new OneTimePasswordDeleted(), deletedOn, party);
    }
  }

  public EntityKey GetEntityKey() => new(EntityType, EntityId, RealmId);

  public bool IsExpired(DateTime? moment = null) => ExpiresOn.HasValue && ExpiresOn.Value.AsUniversalTime() <= (moment?.AsUniversalTime() ?? DateTime.UtcNow);

  public void Fail(DateTime? failedOn = null, ActingParty? party = null)
  {
    Validate();

    Raise(new OneTimePasswordValidationFailed(), failedOn, party);
  }
  private void Handle(OneTimePasswordValidationFailed _)
  {
    AttemptCount++;
  }

  public void Succeed(IReadOnlyDictionary<Identifier, CustomAttributeValue>? customAttributes = null, DateTime? succeededOn = null, ActingParty? party = null)
  {
    Validate();

    Raise(new OneTimePasswordValidationSucceeded(customAttributes), succeededOn, party);
  }
  private void Handle(OneTimePasswordValidationSucceeded @event)
  {
    AttemptCount++;
    HasValidationSucceeded = true;

    if (@event.CustomAttributes is not null)
    {
      foreach (KeyValuePair<Identifier, CustomAttributeValue> customAttribute in @event.CustomAttributes)
      {
        _customAttributes[customAttribute.Key] = customAttribute.Value;
      }
    }
  }

  private void Validate()
  {
    if (HasValidationSucceeded)
    {
      throw new OneTimePasswordAlreadyUsedException(this);
    }
    if (IsExpired())
    {
      throw new OneTimePasswordIsExpiredException(this);
    }
    if (HasReachedMaximumAttempts)
    {
      throw new MaximumAttemptsReachedException(this);
    }
  }
}
