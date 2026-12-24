using Krakenar.Core.Fields.Settings;

namespace Krakenar.Core.Fields.Events;

public sealed record FieldTypeRichTextSettingsChanged(RichTextSettings Settings) : DomainEvent;
