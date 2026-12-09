using Krakenar.EventSourcing;

namespace Krakenar.Core.Localization.Events;

public sealed record LanguageDefaultChanged(bool IsDefault) : DomainEvent;
