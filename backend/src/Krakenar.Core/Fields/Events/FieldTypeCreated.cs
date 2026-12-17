using Krakenar.Contracts.Fields;

namespace Krakenar.Core.Fields.Events;

public sealed record FieldTypeCreated(UniqueName UniqueName, DataType DataType) : DomainEvent;
