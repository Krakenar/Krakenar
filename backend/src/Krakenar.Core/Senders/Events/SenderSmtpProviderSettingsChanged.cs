using Krakenar.Core.Senders.Settings;

namespace Krakenar.Core.Senders.Events;

public sealed record SenderSmtpProviderSettingsChanged(SmtpProviderSettings Settings) : DomainEvent;
