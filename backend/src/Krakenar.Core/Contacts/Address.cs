using FluentValidation;
using Krakenar.Contracts.Contacts;
using Krakenar.Core.Contacts.Validators;
using Logitar;

namespace Krakenar.Core.Contacts;

public sealed class Address : Contact, IAddress
{
  public const int MaximumLength = byte.MaxValue;
  public const int PostalCodeMaximumLength = 32;
  public const int CountryCodeLength = 2;

  public string Street { get; }
  public string Locality { get; }
  public string? PostalCode { get; }
  public string? Region { get; }
  public string Country { get; }

  public Address(string street, string locality, string country, string? postalCode = null, string? region = null, bool isVerified = false) : base(isVerified)
  {
    Street = street.Trim();
    Locality = locality.Trim();
    PostalCode = postalCode?.CleanTrim();
    Region = region?.CleanTrim();
    Country = country.Trim().ToUpperInvariant();
    new AddressValidator().ValidateAndThrow(this);
  }

  public static string Normalize(string value) => value.Trim().ToUpperInvariant();
  public static Address? TryCreate(IAddress? address)
  {
    return address is null ? null : new(address.Street, address.Locality, address.Country, address.PostalCode, address.Region, address.IsVerified);
  }

  public override bool Equals(object? obj) => obj is Address address
    && address.Street == Street
    && address.Locality == Locality
    && address.PostalCode == PostalCode
    && address.Region == Region
    && address.Country == Country;
  public override int GetHashCode() => HashCode.Combine(Street, Locality, PostalCode, Region, Country);
  public override string ToString()
  {
    StringBuilder formatted = new();
    string[] lines = Street.Remove("\r").Split('\n');
    foreach (string line in lines)
    {
      if (!string.IsNullOrWhiteSpace(line))
      {
        formatted.AppendLine(line.Trim());
      }
    }
    formatted.Append(Locality);
    if (Region is not null)
    {
      formatted.Append(' ').Append(Region);
    }
    if (PostalCode is not null)
    {
      formatted.Append(' ').Append(PostalCode);
    }
    formatted.AppendLine();
    formatted.Append(Country);
    return formatted.ToString();
  }
}
