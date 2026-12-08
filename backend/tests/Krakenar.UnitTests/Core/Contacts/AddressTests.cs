using FluentValidation;
using Krakenar.Contracts.Contacts;
using Logitar;

namespace Krakenar.Core.Contacts;

[Trait(Traits.Category, Categories.Unit)]
public class AddressTests
{
  [Theory(DisplayName = "It should trim the components and upper-case the country.")]
  [InlineData("150 Saint-Catherine St W", "Montreal", "CA", "QC", "H2X 3Y2", false)]
  [InlineData(" 150 Saint-Catherine St W", " Montreal ", " ca ", " QC ", " H2X 3Y2 ", true)]
  public void Given_Components_When_ctor_Then_Normalized(string street, string locality, string country, string? region, string? postalCode, bool isVerified)
  {
    Address address = new(street, locality, country, postalCode, region, isVerified);

    Assert.Equal(street.Trim(), address.Street);
    Assert.Equal(locality.Trim(), address.Locality);
    Assert.Equal(postalCode?.CleanTrim(), address.PostalCode);
    Assert.Equal(region?.CleanTrim(), address.Region);
    Assert.Equal(country.Trim().ToUpperInvariant(), address.Country);
    Assert.Equal(isVerified, address.IsVerified);
  }

  [Fact(DisplayName = "TryCreate: it should return null when the payload is missing.")]
  public void Given_Null_When_TryCreate_Then_Null()
  {
    Assert.Null(Address.TryCreate(null));
  }

  [Fact(DisplayName = "TryCreate: it should create an address from a payload.")]
  public void Given_Payload_When_TryCreate_Then_Created()
  {
    AddressPayload payload = new("  1 Main  ", " Town ", " ca ", " H0H 0H0 ", " QC ", isVerified: true);

    Address address = Address.TryCreate(payload)!;

    Assert.Equal("1 Main", address.Street);
    Assert.Equal("Town", address.Locality);
    Assert.Equal("CA", address.Country);
    Assert.Equal("H0H 0H0", address.PostalCode);
    Assert.Equal("QC", address.Region);
    Assert.True(address.IsVerified);
  }

  [Theory(DisplayName = "It should reject an empty street, locality or country.")]
  [InlineData("")]
  [InlineData("  ")]
  public void Given_EmptyComponent_When_ctor_Then_ValidationException(string value)
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new Address(value, value, value));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "NotEmptyValidator" && error.PropertyName == "Street");
    Assert.Contains(exception.Errors, error => error.ErrorCode == "NotEmptyValidator" && error.PropertyName == "Locality");
    Assert.Contains(exception.Errors, error => error.ErrorCode == "NotEmptyValidator" && error.PropertyName == "Country");
  }

  [Fact(DisplayName = "It should reject a component that is too long.")]
  public void Given_TooLong_When_ctor_Then_ValidationException()
  {
    string value = new('A', Address.MaximumLength + 1);

    ValidationException exception = Assert.Throws<ValidationException>(() => new Address(value, value, "CA", value, value));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator" && error.PropertyName == "Street");
    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator" && error.PropertyName == "Locality");
    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator" && error.PropertyName == "Region");
    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator" && error.PropertyName == "PostalCode");
  }

  [Fact(DisplayName = "It should reject a country that is not an ISO 3166-1 alpha-2 code.")]
  public void Given_UnknownCountry_When_ctor_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new Address("1 Main", "Town", "ZZ"));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "CountryCodeValidator" && error.PropertyName == "Country");
  }

  [Fact(DisplayName = "It should reject a country whose length is not two.")]
  public void Given_WrongCountryLength_When_ctor_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new Address("1 Main", "Town", "CAN"));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "ExactLengthValidator" && error.PropertyName == "Country");
  }

  [Fact(DisplayName = "It should format the address on multiple lines.")]
  public void Given_Address_When_ToString_Then_Formatted()
  {
    Address address = new(" Jean Du Pays\r\n \r\n150 Saint-Catherine St W ", " Montreal ", " CA ", " H2X 3Y2 ", " QC ");

    Assert.Equal(string.Join(Environment.NewLine, ["Jean Du Pays", "150 Saint-Catherine St W", "Montreal QC H2X 3Y2", "CA"]), address.ToString());
  }

  [Fact(DisplayName = "It should compare the postal components and ignore verification.")]
  public void Given_Addresses_When_Equals_Then_ComparedWithoutVerification()
  {
    Address left = new("1 Main", "Town", "CA", "H0H 0H0", "QC", isVerified: false);
    Address same = new("1 Main", "Town", "CA", "H0H 0H0", "QC", isVerified: true);
    Address other = new("2 Main", "Town", "CA", "H0H 0H0", "QC");

    Assert.Equal(left, same);
    Assert.Equal(left.GetHashCode(), same.GetHashCode());
    Assert.NotEqual(left, other);
    Assert.False(left.Equals(left.Street));
  }

  [Fact(DisplayName = "Normalize: it should trim and upper-case with the invariant culture.")]
  public void Given_Value_When_Normalize_Then_InvariantUpper()
  {
    Assert.Equal("CA", Address.Normalize(" ca "));
  }
}
