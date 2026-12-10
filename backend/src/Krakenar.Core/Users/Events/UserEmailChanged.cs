using Krakenar.Core.Contacts;

namespace Krakenar.Core.Users.Events;

public sealed record UserEmailChanged(Email? Email) : DomainEvent;
