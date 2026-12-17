using Krakenar.Core;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Events;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal sealed class SenderEntityProjector : IProjector<SenderId>
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public SenderEntityProjector(IApplicationContext applicationContext, KrakenarContext database)
  {
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task ProjectAsync(SenderId senderId, IEnumerable<DomainEvent> changes, CancellationToken cancellationToken)
  {
    SenderEntity? sender = await _database.Senders.SingleOrDefaultAsync(x => x.StreamId == senderId.Value, cancellationToken);
    foreach (DomainEvent change in changes.OrderBy(change => change.Version))
    {
      long expectedVersion = change.Version - 1;

      if (change is EmailSenderCreated emailCreated)
      {
        if (sender is not null)
        {
          throw new InvalidStreamVersionException(sender, expectedVersion);
        }

        sender = new SenderEntity(senderId, _applicationContext.RealmRowId, emailCreated);
        _database.Senders.Add(sender);
      }
      else if (change is PhoneSenderCreated phoneCreated)
      {
        if (sender is not null)
        {
          throw new InvalidStreamVersionException(sender, expectedVersion);
        }

        sender = new SenderEntity(senderId, _applicationContext.RealmRowId, phoneCreated);
        _database.Senders.Add(sender);
      }
      else if (sender is null)
      {
        throw new InvalidStreamVersionException(senderId.Value, expectedVersion);
      }
      else if (sender.Version != expectedVersion)
      {
        throw new InvalidStreamVersionException(sender, expectedVersion);
      }
      else
      {
        switch (change)
        {
          case SenderDefaultChanged defaultChanged:
            sender.Apply(defaultChanged);
            break;
          case SenderDeleted:
            _database.Senders.Remove(sender);
            break;
          case SenderEmailChanged emailChanged:
            sender.Apply(emailChanged);
            break;
          case SenderMailgunSettingsChanged mailgunSettingsChanged:
            sender.Apply(mailgunSettingsChanged);
            break;
          case SenderPhoneChanged phoneChanged:
            sender.Apply(phoneChanged);
            break;
          case SenderSendGridSettingsChanged sendGridSettingsChanged:
            sender.Apply(sendGridSettingsChanged);
            break;
          case SenderSmtpProviderSettingsChanged smtpProviderSettingsChanged:
            sender.Apply(smtpProviderSettingsChanged);
            break;
          case SenderTwilioSettingsChanged twilioSettingsChanged:
            sender.Apply(twilioSettingsChanged);
            break;
          case SenderUpdated updated:
            sender.Apply(updated);
            break;
          default:
            throw new EventNotSupportedException<SenderEntity>(change);
        }
      }
    }
  }
}
