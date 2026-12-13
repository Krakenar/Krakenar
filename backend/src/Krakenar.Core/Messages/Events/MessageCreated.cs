using Krakenar.Core.Localization;
using Krakenar.Core.Senders;
using Krakenar.Core.Templates;

namespace Krakenar.Core.Messages.Events;

public sealed record MessageCreated(
  SenderSummary Sender,
  IReadOnlyCollection<Recipient> Recipients,
  TemplateSummary Template,
  bool IgnoreUserLocale,
  Locale? RequestedLocale,
  Locale ResolvedLocale,
  IReadOnlyDictionary<Identifier, VariableValue>? Variables,
  TemplateSubject? MessageSubject,
  TemplateContent? Body,
  bool IsDemo,
  bool IsDryRun,
  DateTime ScheduledOn) : DomainEvent;
