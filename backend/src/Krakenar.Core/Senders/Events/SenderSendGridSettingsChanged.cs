using Krakenar.Core.Senders.Settings;

namespace Krakenar.Core.Senders.Events;

public sealed record SenderSendGridSettingsChanged(SendGridSettings Settings) : DomainEvent;
