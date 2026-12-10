using Krakenar.Core.Users;

namespace Krakenar.Core.Passwords.Events;

public sealed record OneTimePasswordCreated(
  string PasswordHash,
  UserId? UserId,
  DateTime? ExpiresOn,
  int? MaximumAttempts,
  IReadOnlyDictionary<Identifier, CustomAttributeValue>? CustomAttributes) : DomainEvent;
