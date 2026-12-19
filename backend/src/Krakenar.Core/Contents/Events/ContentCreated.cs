namespace Krakenar.Core.Contents.Events;

public sealed record ContentCreated(ContentTypeId ContentTypeId, ContentLocale Invariant) : DomainEvent;
