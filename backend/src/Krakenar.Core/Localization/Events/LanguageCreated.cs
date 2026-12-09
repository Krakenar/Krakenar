using Krakenar.EventSourcing;

namespace Krakenar.Core.Localization.Events;

public sealed record LanguageCreated(bool IsDefault, Locale Locale) : DomainEvent;
