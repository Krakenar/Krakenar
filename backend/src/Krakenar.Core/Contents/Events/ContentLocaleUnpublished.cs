using Krakenar.Core.Localization;

namespace Krakenar.Core.Contents.Events;

public sealed record ContentLocaleUnpublished(LanguageId? LanguageId) : DomainEvent;
