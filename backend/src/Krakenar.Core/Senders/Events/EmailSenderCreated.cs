using Krakenar.Contracts.Senders;
using Krakenar.Core.Contacts;

namespace Krakenar.Core.Senders.Events;

public sealed record EmailSenderCreated(bool IsDefault, Email Email, SenderProvider Provider) : DomainEvent;
