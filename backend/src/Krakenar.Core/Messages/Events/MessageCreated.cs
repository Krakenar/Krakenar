using Krakenar.Core.Localization;
using Krakenar.Core.Templates;

namespace Krakenar.Core.Messages.Events;

public sealed record MessageCreated(
  MessageSender Sender,
  IReadOnlyCollection<Recipient> Recipients,
  MessageTemplate Template,
  bool IgnoreUserLocale,
  Locale? RequestedLocale,
  Locale ResolvedLocale,
  IReadOnlyDictionary<Identifier, VariableValue>? Variables,
  TemplateSubject? MessageSubject,
  TemplateContent Body,
  bool IsDemo,
  bool IsDryRun,
  DateTime ScheduledOn) : DomainEvent;
