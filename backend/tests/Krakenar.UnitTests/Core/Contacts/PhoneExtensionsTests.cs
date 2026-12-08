using Krakenar.Contracts.Contacts;

namespace Krakenar.Core.Contacts;

[Trait(Traits.Category, Categories.Unit)]
public class PhoneExtensionsTests
{
  [Fact(DisplayName = "FormatToE164: it should format a phone number.")]
  public void Given_Phone_When_FormatToE164_Then_Formatted()
  {
    PhonePayload phone = new("(514) 845-4636", "CA", "123");

    Assert.Equal("+15148454636", phone.FormatToE164());
  }

  [Fact(DisplayName = "IsValid: it should return true for a valid phone number.")]
  public void Given_ValidPhone_When_IsValid_Then_True()
  {
    Assert.True(new PhonePayload("+15148454636", "CA").IsValid());
  }

  [Fact(DisplayName = "IsValid: it should return false for an invalid phone number.")]
  public void Given_InvalidPhone_When_IsValid_Then_False()
  {
    Assert.False(new PhonePayload("not-a-phone", "CA").IsValid());
  }
}
