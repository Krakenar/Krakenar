using FluentValidation;

namespace Krakenar.Core.Fields;

[Trait(Traits.Category, Categories.Unit)]
public class FieldValueTests
{
  [Theory(DisplayName = "ctor: it should trim the value.")]
  [InlineData(" hello ", "hello")]
  [InlineData("\ttrue\n", "true")]
  public void Given_PaddedValue_When_Constructed_Then_Trimmed(string input, string expected)
  {
    FieldValue fieldValue = new(input);

    Assert.Equal(expected, fieldValue.Value);
  }

  [Theory(DisplayName = "ctor: it should reject null, empty or white-space values.")]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData("\t\n")]
  public void Given_BlankValue_When_Constructed_Then_ValidationException(string value)
  {
    Assert.Throws<ValidationException>(() => new FieldValue(value));
  }

  [Fact(DisplayName = "Equals: it should compare by value.")]
  public void Given_SameValue_When_Equals_Then_True()
  {
    FieldValue left = new("alpha");
    FieldValue right = new("alpha");

    Assert.Equal(left, right);
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
  }

  [Fact(DisplayName = "Equals: it should differ when values differ.")]
  public void Given_DifferentValues_When_Equals_Then_False()
  {
    Assert.NotEqual(new FieldValue("alpha"), new FieldValue("beta"));
  }
}