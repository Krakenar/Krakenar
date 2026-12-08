namespace Krakenar.Contracts.Contacts;

public record AddressDto : ContactDto, IAddress
{
  public string Street { get; set; } = string.Empty;
  public string Locality { get; set; } = string.Empty;
  public string? PostalCode { get; set; }
  public string? Region { get; set; }
  public string Country { get; set; } = string.Empty;
  public string Formatted { get; set; } = string.Empty;

  public AddressDto() : base()
  {
  }

  public AddressDto(IAddress address, string formatted)
    : this(address.Street, address.Locality, address.PostalCode, address.Region, address.Country, formatted, address.IsVerified)
  {
  }

  public AddressDto(string street, string locality, string? postalCode, string? region, string country, string formatted, bool isVerified = false)
    : base(isVerified)
  {
    Street = street;
    Locality = locality;
    PostalCode = postalCode;
    Region = region;
    Country = country;
    Formatted = formatted;
  }
}
