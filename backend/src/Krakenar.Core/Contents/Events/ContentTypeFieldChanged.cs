using Krakenar.Core.Fields;

namespace Krakenar.Core.Contents.Events;

public sealed record ContentTypeFieldChanged(FieldDefinition Field) : DomainEvent;
