namespace Krakenar.Core.Contents.Events;

public sealed record ContentTypeFieldsSwapped(Guid FirstId, Guid SecondId) : DomainEvent;
