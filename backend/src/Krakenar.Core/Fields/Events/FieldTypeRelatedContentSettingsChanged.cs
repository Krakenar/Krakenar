using Krakenar.Core.Fields.Settings;

namespace Krakenar.Core.Fields.Events;

public sealed record FieldTypeRelatedContentSettingsChanged(RelatedContentSettings Settings) : DomainEvent;
