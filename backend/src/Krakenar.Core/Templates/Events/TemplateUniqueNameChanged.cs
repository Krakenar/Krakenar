namespace Krakenar.Core.Templates.Events;

public sealed record TemplateUniqueNameChanged(UniqueName UniqueName) : DomainEvent;
