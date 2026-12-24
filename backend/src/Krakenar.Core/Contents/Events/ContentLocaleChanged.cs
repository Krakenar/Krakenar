using Krakenar.Core.Localization;

namespace Krakenar.Core.Contents.Events;

public sealed record ContentLocaleChanged(LanguageId? LanguageId, ContentLocale Locale) : DomainEvent;
