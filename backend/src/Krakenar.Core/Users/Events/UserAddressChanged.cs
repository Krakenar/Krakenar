using Krakenar.Core.Contacts;

namespace Krakenar.Core.Users.Events;

public sealed record UserAddressChanged(Address? Address) : DomainEvent;
