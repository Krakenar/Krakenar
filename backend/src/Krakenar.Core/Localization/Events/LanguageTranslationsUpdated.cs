namespace Krakenar.Core.Localization.Events;

public sealed record LanguageTranslationsUpdated(IReadOnlyDictionary<Identifier, TranslationValue?> Translations) : DomainEvent;
