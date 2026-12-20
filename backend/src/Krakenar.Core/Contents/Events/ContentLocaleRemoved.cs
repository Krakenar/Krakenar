using Krakenar.Core.Localization;

namespace Krakenar.Core.Contents.Events;

public sealed record ContentLocaleRemoved(LanguageId LanguageId) : DomainEvent;
