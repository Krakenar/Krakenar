namespace Krakenar.Core.Templates.Events;

public sealed record TemplateCreated(UniqueName UniqueName, TemplateContent Content) : DomainEvent;
