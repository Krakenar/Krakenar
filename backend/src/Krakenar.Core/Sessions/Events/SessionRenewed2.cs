using Krakenar.EventSourcing;

namespace Krakenar.Core.Sessions.Events;

public sealed record SessionRenewed2(string SecretHash) : DomainEvent; // TODO(fpion): custom attributes
