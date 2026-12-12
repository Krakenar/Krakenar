using Krakenar.Contracts.Senders;
using Krakenar.Core.Contacts;

namespace Krakenar.Core.Senders.Events;

public sealed record PhoneSenderCreated(bool IsDefault, Phone Phone, SenderProvider Provider) : DomainEvent;
