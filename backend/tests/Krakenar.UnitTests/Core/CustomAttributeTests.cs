using FluentValidation;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class CustomAttributeTests
{
  [Fact(DisplayName = "It should trim the value and compare the key and the value.")]
  public void Given_PaddedValue_When_ctor_Then_Trimmed()
  {
    Identifier key = new("key");
    CustomAttribute attribute = new(key, "  value  ");
    CustomAttribute same = new(new Identifier("key"), "value");
    CustomAttribute other = new(key, "other");

    Assert.Equal("value", attribute.Value);
    Assert.Equal(attribute, same);
    Assert.Equal(attribute.GetHashCode(), same.GetHashCode());
    Assert.NotEqual(attribute, other);
    Assert.Contains("key", attribute.ToString());
    Assert.Contains("value", attribute.ToString());
  }

  [Theory(DisplayName = "It should reject an empty value.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyValue_When_ctor_Then_ValidationException(string value)
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new CustomAttribute(new Identifier("key"), value));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "NotEmptyValidator");
  }
}
