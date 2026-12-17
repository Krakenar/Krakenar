using Krakenar.Core.Fields.Settings;

namespace Krakenar.Core.Fields.Events;

public sealed record FieldTypeNumberSettingsChanged(NumberSettings Settings) : DomainEvent;
