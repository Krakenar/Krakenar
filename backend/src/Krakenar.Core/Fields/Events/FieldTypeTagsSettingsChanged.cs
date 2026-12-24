using Krakenar.Core.Fields.Settings;

namespace Krakenar.Core.Fields.Events;

public sealed record FieldTypeTagsSettingsChanged(TagsSettings Settings) : DomainEvent;
