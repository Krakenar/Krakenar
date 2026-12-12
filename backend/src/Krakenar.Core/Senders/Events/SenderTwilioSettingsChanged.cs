using Krakenar.Core.Senders.Settings;

namespace Krakenar.Core.Senders.Events;

public sealed record SenderTwilioSettingsChanged(TwilioSettings Settings) : DomainEvent;
