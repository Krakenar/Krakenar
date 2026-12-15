using Krakenar.Contracts.Senders;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Contacts;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Events;
using Krakenar.Core.Senders.Settings;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class SenderEntity : AggregateEntity, IRealmScopedEntity
{
  public int SenderId { get; private set; }

  public RealmEntity? Realm { get; private set; }
  public int? RealmId { get; private set; }
  public Guid Id { get; private set; }

  public SenderKind Kind { get; private set; }
  public bool IsDefault { get; private set; }

  public string? EmailAddress { get; private set; }
  public string? EmailAddressNormalized { get; private set; }
  public bool IsEmailVerified { get; private set; }

  public string? PhoneCountryCode { get; private set; }
  public string? PhoneNumber { get; private set; }
  public string? PhoneExtension { get; private set; }
  public string? PhoneE164Formatted { get; private set; }
  public bool IsPhoneVerified { get; private set; }

  public string? DisplayName { get; private set; }
  public string? Description { get; private set; }

  public SenderProvider Provider { get; private set; }
  public string? Settings { get; private set; }

  public SenderEntity(SenderId senderId, int? realmId, EmailSenderCreated @event) : base(senderId.StreamId, @event)
  {
    RealmId = realmId;
    Id = senderId.EntityId;

    Kind = SenderKind.Email;
    IsDefault = @event.IsDefault;
    Provider = @event.Provider;

    SetEmail(@event.Email);
  }

  public SenderEntity(SenderId senderId, int? realmId, PhoneSenderCreated @event) : base(senderId.StreamId, @event)
  {
    RealmId = realmId;
    Id = senderId.EntityId;

    Kind = SenderKind.Phone;
    IsDefault = @event.IsDefault;
    Provider = @event.Provider;

    SetPhone(@event.Phone);
  }

  private SenderEntity() : base()
  {
  }

  public void Apply(SenderDefaultChanged @event)
  {
    base.Apply(@event);

    IsDefault = @event.IsDefault;
  }

  public void Apply(SenderEmailChanged @event)
  {
    base.Apply(@event);

    SetEmail(@event.Email);
  }

  public void Apply(SenderPhoneChanged @event)
  {
    base.Apply(@event);

    SetPhone(@event.Phone);
  }

  public void Apply(SenderMailgunSettingsChanged @event)
  {
    base.Apply(@event);

    SetSettings(@event.Settings);
  }

  public void Apply(SenderSendGridSettingsChanged @event)
  {
    base.Apply(@event);

    SetSettings(@event.Settings);
  }

  public void Apply(SenderSmtpProviderSettingsChanged @event)
  {
    base.Apply(@event);

    SetSettings(@event.Settings);
  }

  public void Apply(SenderTwilioSettingsChanged @event)
  {
    base.Apply(@event);

    SetSettings(@event.Settings);
  }

  public void Apply(SenderUpdated @event)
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
  }

  public override IReadOnlyCollection<ActorId> GetActorIds()
  {
    HashSet<ActorId> actorIds = new(base.GetActorIds());
    if (Realm is not null)
    {
      actorIds.AddRange(Realm.GetActorIds());
    }
    return actorIds;
  }

  private void SetEmail(Email email)
  {
    EmailAddress = email.Address;
    EmailAddressNormalized = email.Normalized;
    IsEmailVerified = email.IsVerified;
  }

  private void SetPhone(Phone phone)
  {
    PhoneCountryCode = phone.CountryCode;
    PhoneNumber = phone.Number;
    PhoneExtension = phone.Extension;
    PhoneE164Formatted = phone.FormatToE164();
    IsPhoneVerified = phone.IsVerified;
  }

  private void SetSettings(SenderSettings settings)
  {
    Settings = JsonSerializer.Serialize(settings);
  }

  public override string ToString()
  {
    StringBuilder sender = new();
    if (DisplayName is not null)
    {
      sender.Append(DisplayName).Append(" <");
    }
    switch (Kind)
    {
      case SenderKind.Email:
        sender.Append(EmailAddress);
        break;
      case SenderKind.Phone:
        sender.Append(PhoneE164Formatted ?? PhoneNumber);
        break;
      default:
        throw new SenderKindNotSupportedException(Kind);
    }
    if (DisplayName is not null)
    {
      sender.Append('>');
    }
    return sender.Append(" | ").Append(base.ToString()).ToString();
  }
}
