namespace Krakenar.Core.Contents.Events;

public sealed record ContentTypeCreated(bool IsInvariant, UniqueName UniqueName) : DomainEvent;
