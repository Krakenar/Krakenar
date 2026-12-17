using Krakenar.Core.Fields.Settings;

namespace Krakenar.Core.Fields.Events;

public sealed record FieldTypeBooleanSettingsChanged(BooleanSettings Settings) : DomainEvent;
