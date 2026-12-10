using Krakenar.Core.Contacts;

namespace Krakenar.Core.Users.Events;

public sealed record UserPhoneChanged(Phone? Phone) : DomainEvent;
