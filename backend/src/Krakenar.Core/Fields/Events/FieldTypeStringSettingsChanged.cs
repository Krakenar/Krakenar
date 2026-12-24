using Krakenar.Core.Fields.Settings;

namespace Krakenar.Core.Fields.Events;

public sealed record FieldTypeStringSettingsChanged(StringSettings Settings) : DomainEvent;
