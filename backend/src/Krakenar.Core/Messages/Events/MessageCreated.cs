namespace Krakenar.Core.Messages.Events;

public sealed record MessageCreated(
  // TODO(fpion): Subject
  // TODO(fpion): Body
  // TODO(fpion): Recipients
  // TODO(fpion): SenderSummary
  // TODO(fpion): TemplateSummary
  bool IgnoreUserLocale,
  // TODO(fpion): locales; User? Target? Fallback? Default?
  // TODO(fpion): Variables
  bool IsDemo) : DomainEvent;
