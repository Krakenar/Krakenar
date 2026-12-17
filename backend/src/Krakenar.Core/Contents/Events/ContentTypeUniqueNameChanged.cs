namespace Krakenar.Core.Contents.Events;

public sealed record ContentTypeUniqueNameChanged(UniqueName UniqueName) : DomainEvent;
