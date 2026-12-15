using Krakenar.Contracts;
using Krakenar.Contracts.Senders;
using Krakenar.Core.Actors;
using Krakenar.Core.Contacts;
using Krakenar.Core.Realms;
using Krakenar.Core.Senders.Events;
using Krakenar.Core.Senders.Settings;

namespace Krakenar.Core.Senders;

public sealed class Sender : AggregateRoot, IEntityProvider
{
  public const string EntityType = "Sender";

  public new SenderId Id => new(base.Id);
  public StreamId StreamId => Id.StreamId;
  public RealmId? RealmId => Id.RealmId;
  public Guid EntityId => Id.EntityId;

  public SenderKind Kind { get; private set; }
  public bool IsDefault { get; private set; }

  private Email? _email = null;
  public Email Email
  {
    get
    {
      if (Kind != SenderKind.Email)
      {
        throw new InvalidOperationException($"The sender kind '{SenderKind.Email}' was not expected ({Kind}).");
      }
      return _email ?? throw new InvalidOperationException("The sender has not been initialized.");
    }
  }
  private Phone? _phone = null;
  public Phone Phone
  {
    get
    {
      if (Kind != SenderKind.Phone)
      {
        throw new InvalidOperationException($"The sender kind '{SenderKind.Phone}' was not expected ({Kind}).");
      }
      return _phone ?? throw new InvalidOperationException("The sender has not been initialized.");
    }
  }
  public DisplayName? DisplayName { get; private set; }
  public Description? Description { get; private set; }

  public SenderProvider Provider { get; private set; }
  private SenderSettings? _settings = null;
  public SenderSettings Settings => _settings ?? throw new InvalidOperationException("The sender has not been initialized.");

  public Sender() : base()
  {
  }

  public Sender(SenderId id, Email email, SenderSettings settings, bool isDefault = false, DateTime? createdOn = null, ActingParty? party = null)
    : base(id.StreamId)
  {
    if (!AreCompatible(SenderKind.Email, settings.Provider))
    {
      throw new ArgumentException($"The sender kind '{SenderKind.Email}' and provider '{settings.Provider}' are not compatible.", nameof(settings));
    }

    Raise(new EmailSenderCreated(isDefault, email, settings.Provider), createdOn, party);

    SetSettings(settings, createdOn, party);
  }
  private void Handle(EmailSenderCreated @event)
  {
    Kind = SenderKind.Email;
    IsDefault = @event.IsDefault;

    _email = @event.Email;

    Provider = @event.Provider;
  }

  public Sender(SenderId id, Phone phone, SenderSettings settings, bool isDefault = false, DateTime? createdOn = null, ActingParty? party = null)
    : base(id.StreamId)
  {
    if (!AreCompatible(SenderKind.Phone, settings.Provider))
    {
      throw new ArgumentException($"The sender kind '{SenderKind.Phone}' and provider '{settings.Provider}' are not compatible.", nameof(settings));
    }

    Raise(new PhoneSenderCreated(isDefault, phone, settings.Provider), createdOn, party);

    SetSettings(settings, createdOn, party);
  }
  private void Handle(PhoneSenderCreated @event)
  {
    Kind = SenderKind.Phone;
    IsDefault = @event.IsDefault;

    _phone = @event.Phone;

    Provider = @event.Provider;
  }

  public static bool AreCompatible(SenderKind kind, SenderProvider provider)
  {
    switch (provider)
    {
      case SenderProvider.Mailgun:
      case SenderProvider.SendGrid:
      case SenderProvider.SmtpProvider:
        return kind == SenderKind.Email;
      case SenderProvider.Twilio:
        return kind == SenderKind.Phone;
      default:
        throw new SenderProviderNotSupportedException(provider);
    }
  }

  public void Delete(DateTime? deletedOn = null, ActingParty? party = null)
  {
    if (!IsDeleted)
    {
      Raise(new SenderDeleted(), deletedOn, party);
    }
  }

  public EntityKey GetEntityKey() => new(EntityType, EntityId, RealmId);

  public void SetDefault(bool isDefault = true, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (IsDefault != isDefault)
    {
      Raise(new SenderDefaultChanged(isDefault), changedOn, party);
    }
  }
  private void Handle(SenderDefaultChanged @event)
  {
    IsDefault = @event.IsDefault;
  }

  public void SetEmail(Email email, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (Kind != SenderKind.Email)
    {
      throw new InvalidOperationException($"The sender kind '{SenderKind.Email}' was not expected ({Kind}).");
    }

    if (!Equals(Email, email))
    {
      Raise(new SenderEmailChanged(email), changedOn, party);
    }
  }
  private void Handle(SenderEmailChanged @event)
  {
    _email = @event.Email;
  }

  public void SetPhone(Phone phone, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (Kind != SenderKind.Phone)
    {
      throw new InvalidOperationException($"The sender kind '{SenderKind.Phone}' was not expected ({Kind}).");
    }

    if (!Equals(Phone, phone))
    {
      Raise(new SenderPhoneChanged(phone), changedOn, party);
    }
  }
  private void Handle(SenderPhoneChanged @event)
  {
    _phone = @event.Phone;
  }

  public void SetSettings(SenderSettings settings, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (Provider != settings.Provider)
    {
      throw new ArgumentException($"The sender provider '{settings.Provider}' was not expected ({Provider}).", nameof(settings));
    }

    switch (settings)
    {
      case MailgunSettings mailgun:
        if (!Equals(_settings, settings))
        {
          Raise(new SenderMailgunSettingsChanged(mailgun), changedOn, party);
        }
        break;
      case SendGridSettings sendGrid:
        if (!Equals(_settings, settings))
        {
          Raise(new SenderSendGridSettingsChanged(sendGrid), changedOn, party);
        }
        break;
      case SmtpProviderSettings smtpProvider:
        if (!Equals(_settings, settings))
        {
          Raise(new SenderSmtpProviderSettingsChanged(smtpProvider), changedOn, party);
        }
        break;
      case TwilioSettings twilio:
        if (!Equals(_settings, settings))
        {
          Raise(new SenderTwilioSettingsChanged(twilio), changedOn, party);
        }
        break;
      default:
        throw new SenderProviderNotSupportedException(settings.Provider);
    }
  }
  private void Handle(SenderMailgunSettingsChanged @event)
  {
    _settings = @event.Settings;
  }
  private void Handle(SenderSendGridSettingsChanged @event)
  {
    _settings = @event.Settings;
  }
  private void Handle(SenderSmtpProviderSettingsChanged @event)
  {
    _settings = @event.Settings;
  }
  private void Handle(SenderTwilioSettingsChanged @event)
  {
    _settings = @event.Settings;
  }

  public void Update(Optional<DisplayName>? displayName, Optional<Description>? description, DateTime? updatedOn = null, ActingParty? party = null)
  {
    SenderUpdated @event = new(
      displayName is null || Equals(DisplayName, displayName.Value) ? null : displayName,
      description is null || Equals(Description, description.Value) ? null : description);

    if (@event.HasChanges)
    {
      Raise(@event, updatedOn, party);
    }
  }
  private void Handle(SenderUpdated @event)
  {
    if (@event.DisplayName is not null)
    {
      DisplayName = @event.DisplayName.Value;
    }
    if (@event.Description is not null)
    {
      Description = @event.Description.Value;
    }
  }

  public override string ToString() => Kind switch
  {
    SenderKind.Email => DisplayName is null ? Email.ToString() : $"{DisplayName} <{Email}>",
    SenderKind.Phone => DisplayName is null ? Phone.ToString() : $"{DisplayName} <{Phone}>",
    _ => throw new SenderKindNotSupportedException(Kind),
  };
}
