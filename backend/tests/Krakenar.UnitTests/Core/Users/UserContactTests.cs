using Krakenar.Builders;
using Krakenar.Contracts.Contacts;
using Krakenar.Core.Contacts;
using Krakenar.Core.Users.Events;

namespace Krakenar.Core.Users;

[Trait(Traits.Category, Categories.Unit)]
public class UserContactTests
{
  [Fact(DisplayName = "SetEmail: it should set the email and raise UserEmailChanged.")]
  public void Given_Email_When_SetEmail_Then_Updated()
  {
    User user = new UserBuilder().WithUniqueName("ada").Build();
    user.ClearChanges();
    Email email = new("ada@example.com", isVerified: true);

    user.SetEmail(email);

    Assert.Equal(email, user.Email);
    Assert.True(user.IsConfirmed);
    UserEmailChanged @event = Assert.IsType<UserEmailChanged>(Assert.Single(user.Changes));
    Assert.Equal(email, @event.Email);
  }

  [Fact(DisplayName = "SetPhone: it should set the phone and raise UserPhoneChanged.")]
  public void Given_Phone_When_SetPhone_Then_Updated()
  {
    User user = new UserBuilder().WithUniqueName("ada").Build();
    user.ClearChanges();
    Phone phone = new("+15145550100", countryCode: "CA", extension: null, isVerified: true);

    user.SetPhone(phone);

    Assert.Equal(phone, user.Phone);
    Assert.True(user.IsConfirmed);
    UserPhoneChanged @event = Assert.IsType<UserPhoneChanged>(Assert.Single(user.Changes));
    Assert.Equal(phone, @event.Phone);
  }

  [Fact(DisplayName = "SetAddress: it should set the address and raise UserAddressChanged.")]
  public void Given_Address_When_SetAddress_Then_Updated()
  {
    User user = new UserBuilder().WithUniqueName("ada").Build();
    user.ClearChanges();
    Address address = new("123 Main St", "Montreal", "CA", isVerified: true);

    user.SetAddress(address);

    Assert.Equal(address, user.Address);
    Assert.True(user.IsConfirmed);
    UserAddressChanged @event = Assert.IsType<UserAddressChanged>(Assert.Single(user.Changes));
    Assert.Equal(address, @event.Address);
  }
}
