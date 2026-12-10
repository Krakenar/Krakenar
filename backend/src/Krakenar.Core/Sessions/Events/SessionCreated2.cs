using Krakenar.Core.Users;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Sessions.Events;

public sealed record SessionCreated2(UserId UserId, string? SecretHash) : DomainEvent; // TODO(fpion): custom attributes
