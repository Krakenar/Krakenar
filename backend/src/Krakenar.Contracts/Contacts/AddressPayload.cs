namespace Krakenar.Contracts.Contacts;

public record AddressPayload : ContactPayload, IAddress
{
  public string Street { get; set; } = string.Empty;
  public string Locality { get; set; } = string.Empty;
  public string? PostalCode { get; set; }
  public string? Region { get; set; }
  public string Country { get; set; } = string.Empty;

  public AddressPayload() : base()
  {
  }

  public AddressPayload(string street, string locality, string country, string? postalCode = null, string? region = null, bool isVerified = false)
    : base(isVerified)
  {
    Street = street;
    Locality = locality;
    Country = country;
    PostalCode = postalCode;
    Region = region;
  }
}
