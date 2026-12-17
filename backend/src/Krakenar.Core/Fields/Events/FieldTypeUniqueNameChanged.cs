namespace Krakenar.Core.Fields.Events;

public sealed record FieldTypeUniqueNameChanged(UniqueName UniqueName) : DomainEvent;
