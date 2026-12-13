using FluentValidation;

namespace Krakenar.Core.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class VariableValueTests
{
  [Fact(DisplayName = "ctor: it should trim and store a valid value.")]
  public void Given_ValidValue_When_ctor_Then_TrimmedAndStored()
  {
    VariableValue value = new("  Ada  ");

    Assert.Equal("Ada", value.Value);
    Assert.Equal("Ada", value.ToString());
  }

  [Theory(DisplayName = "ctor: it should throw ValidationException when empty or whitespace.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyOrWhitespace_When_ctor_Then_ValidationException(string value)
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new VariableValue(value));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(VariableValue.Value) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Equals & GetHashCode: it should compare values by trimmed content.")]
  public void Given_Values_When_Equals_Then_ComparedByValue()
  {
    VariableValue first = new("token");
    VariableValue same = new("  token  ");
    VariableValue other = new("other");

    Assert.Equal(first, same);
    Assert.Equal(first.GetHashCode(), same.GetHashCode());
    Assert.NotEqual(first, other);
    Assert.False(first.Equals(null));
  }
}
