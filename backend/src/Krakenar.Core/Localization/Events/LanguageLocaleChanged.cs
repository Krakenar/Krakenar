using Krakenar.EventSourcing;

namespace Krakenar.Core.Localization.Events;

public sealed record LanguageLocaleChanged(Locale Locale) : DomainEvent;
