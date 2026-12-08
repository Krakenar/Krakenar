using Bogus;
using Krakenar.Builders;
using Krakenar.Core.Actors;
using Krakenar.Core.Contacts;
using Krakenar.Core.Users.Events;
using Logitar;

namespace Krakenar.Core.Users;

[Trait(Traits.Category, Categories.Unit)]
public class UserContactTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "SetAddress: it should store the address, the formatted value and the verification.")]
  public void Given_Address_When_SetAddress_Then_Stored()
  {
    ActingParty party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    User user = new UserBuilder().WithUniqueName("admin").WithParty(party).Build();
    user.ClearChanges();
    DateTime changedOn = new(2026, 4, 5, 6, 7, 8, DateTimeKind.Utc);
    Address address = new("  1 Main  ", " Town ", " ca ", " H0H 0H0 ", " QC ", isVerified: true);

    user.SetAddress(address, changedOn, party);

    Assert.Equal("1 Main", user.AddressStreet);
    Assert.Equal("Town", user.AddressLocality);
    Assert.Equal("CA", user.AddressCountry);
    Assert.Equal("H0H 0H0", user.AddressPostalCode);
    Assert.Equal("QC", user.AddressRegion);
    Assert.Equal(address.ToString(), user.AddressFormatted);
    Assert.Equal(party.Principal.GetActorId(), user.AddressVerifiedBy);
    Assert.Equal(changedOn.AsUniversalTime(), user.AddressVerifiedOn);
    Assert.True(user.IsAddressVerified);
    Assert.True(user.IsConfirmed);
    UserAddressChanged changed = Assert.IsType<UserAddressChanged>(Assert.Single(user.Changes));
    Assert.Null(changed.Street.Old);
    Assert.Equal("1 Main", changed.Street.New);
    Assert.False(changed.IsVerified.Old);
    Assert.True(changed.IsVerified.New);
  }

  [Fact(DisplayName = "SetAddress: it should clear the address when the value is null.")]
  public void Given_NullAddress_When_SetAddress_Then_Cleared()
  {
    User user = new UserBuilder().WithUniqueName("admin").WithAddress(new Contracts.Contacts.AddressPayload("1 Main", "Town", "CA")).Build();
    user.ClearChanges();

    user.SetAddress(null);

    Assert.Null(user.AddressStreet);
    Assert.Null(user.AddressLocality);
    Assert.Null(user.AddressCountry);
    Assert.Null(user.AddressPostalCode);
    Assert.Null(user.AddressRegion);
    Assert.Null(user.AddressFormatted);
    Assert.Null(user.AddressVerifiedBy);
    Assert.Null(user.AddressVerifiedOn);
    Assert.False(user.IsAddressVerified);
  }

  [Fact(DisplayName = "SetAddress: it should ignore an unchanged address.")]
  public void Given_SameAddress_When_SetAddress_Then_Ignored()
  {
    Address address = new("1 Main", "Town", "CA");
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.SetAddress(address);
    user.ClearChanges();

    user.SetAddress(new Address("1 Main", "Town", "CA"));

    Assert.False(user.HasChanges);
  }

  [Fact(DisplayName = "SetEmail: it should store the email, its normalized form and the verification.")]
  public void Given_Email_When_SetEmail_Then_Stored()
  {
    ActingParty party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    User user = new UserBuilder().WithUniqueName("admin").WithParty(party).Build();
    user.ClearChanges();
    DateTime changedOn = new(2026, 4, 5, 6, 7, 8, DateTimeKind.Utc);

    user.SetEmail(new Email("  ada@example.com  ", isVerified: true), changedOn, party);

    Assert.Equal("ada@example.com", user.EmailAddress);
    Assert.Equal("ADA@EXAMPLE.COM", user.EmailAddressNormalized);
    Assert.Equal(party.Principal.GetActorId(), user.EmailVerifiedBy);
    Assert.Equal(changedOn.AsUniversalTime(), user.EmailVerifiedOn);
    Assert.True(user.IsEmailVerified);
    Assert.True(user.IsConfirmed);
    UserEmailChanged changed = Assert.IsType<UserEmailChanged>(Assert.Single(user.Changes));
    Assert.Null(changed.Address.Old);
    Assert.Equal("ada@example.com", changed.Address.New);
    Assert.False(changed.IsVerified.Old);
    Assert.True(changed.IsVerified.New);
  }

  [Fact(DisplayName = "SetEmail: it should clear the email when the value is null.")]
  public void Given_NullEmail_When_SetEmail_Then_Cleared()
  {
    User user = new UserBuilder().WithUniqueName("admin").WithEmail(new Contracts.Contacts.EmailPayload("ada@example.com", isVerified: true)).Build();
    user.ClearChanges();

    user.SetEmail(null);

    Assert.Null(user.EmailAddress);
    Assert.Null(user.EmailAddressNormalized);
    Assert.Null(user.EmailVerifiedBy);
    Assert.Null(user.EmailVerifiedOn);
    Assert.False(user.IsEmailVerified);
  }

  [Fact(DisplayName = "SetEmail: it should ignore an unchanged email.")]
  public void Given_SameEmail_When_SetEmail_Then_Ignored()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.SetEmail(new Email("ada@example.com"));
    user.ClearChanges();

    user.SetEmail(new Email("ada@example.com"));

    Assert.False(user.HasChanges);
  }

  [Fact(DisplayName = "SetPhone: it should store the phone, the E.164 form and the verification.")]
  public void Given_Phone_When_SetPhone_Then_Stored()
  {
    ActingParty party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    User user = new UserBuilder().WithUniqueName("admin").WithParty(party).Build();
    user.ClearChanges();
    DateTime changedOn = new(2026, 4, 5, 6, 7, 8, DateTimeKind.Utc);
    Phone phone = new("  (514) 845-4636  ", " ca ", " 123 ", isVerified: true);

    user.SetPhone(phone, changedOn, party);

    Assert.Equal("CA", user.PhoneCountryCode);
    Assert.Equal("(514) 845-4636", user.PhoneNumber);
    Assert.Equal("123", user.PhoneExtension);
    Assert.Equal("+15148454636", user.PhoneE164Formatted);
    Assert.Equal(party.Principal.GetActorId(), user.PhoneVerifiedBy);
    Assert.Equal(changedOn.AsUniversalTime(), user.PhoneVerifiedOn);
    Assert.True(user.IsPhoneVerified);
    Assert.True(user.IsConfirmed);
    UserPhoneChanged changed = Assert.IsType<UserPhoneChanged>(Assert.Single(user.Changes));
    Assert.Null(changed.Number.Old);
    Assert.Equal("(514) 845-4636", changed.Number.New);
    Assert.False(changed.IsVerified.Old);
    Assert.True(changed.IsVerified.New);
  }

  [Fact(DisplayName = "SetPhone: it should clear the phone when the value is null.")]
  public void Given_NullPhone_When_SetPhone_Then_Cleared()
  {
    User user = new UserBuilder().WithUniqueName("admin").WithPhone(new Contracts.Contacts.PhonePayload("(514) 845-4636", "CA")).Build();
    user.ClearChanges();

    user.SetPhone(null);

    Assert.Null(user.PhoneCountryCode);
    Assert.Null(user.PhoneNumber);
    Assert.Null(user.PhoneExtension);
    Assert.Null(user.PhoneE164Formatted);
    Assert.Null(user.PhoneVerifiedBy);
    Assert.Null(user.PhoneVerifiedOn);
    Assert.False(user.IsPhoneVerified);
  }

  [Fact(DisplayName = "SetPhone: it should ignore an unchanged phone.")]
  public void Given_SamePhone_When_SetPhone_Then_Ignored()
  {
    Phone phone = new("(514) 845-4636", "CA");
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.SetPhone(phone);
    user.ClearChanges();

    user.SetPhone(new Phone("(514) 845-4636", "CA"));

    Assert.False(user.HasChanges);
  }
}
