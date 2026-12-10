using Krakenar.Core.Contacts;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Users.Events;

public sealed record UserPhoneChanged(Phone? Phone) : DomainEvent;
