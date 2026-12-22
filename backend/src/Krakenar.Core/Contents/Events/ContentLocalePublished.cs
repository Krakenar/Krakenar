using Krakenar.Core.Localization;

namespace Krakenar.Core.Contents.Events;

public sealed record ContentLocalePublished(LanguageId? LanguageId) : DomainEvent;
