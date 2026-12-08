namespace Krakenar.Core.Users.Events;

public sealed class UserAddressChanged : HistoryEvent
{
  public Change<string> Street { get; }
  public Change<string> Locality { get; }
  public Change<string> PostalCode { get; }
  public Change<string> Region { get; }
  public Change<string> Country { get; }
  public Change<bool> IsVerified { get; }

  public UserAddressChanged(
    Change<string> street,
    Change<string> locality,
    Change<string> postalCode,
    Change<string> region,
    Change<string> country,
    Change<bool> isVerified)
  {
    Street = street;
    Locality = locality;
    PostalCode = postalCode;
    Region = region;
    Country = country;
    IsVerified = isVerified;
  }
}
