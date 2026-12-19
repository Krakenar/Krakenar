namespace Krakenar.Core.Contents.Events;

public sealed record ContentTypeFieldRemoved(Guid FieldId) : DomainEvent;
