using Krakenar.Core.Cqrs;

namespace Krakenar.Core.Cqrs;

[Trait(Traits.Category, Categories.Unit)]
public class UnitTests
{
  [Fact(DisplayName = "Value: it should be the default unit.")]
  public void Given_Value_When_Read_Then_DefaultUnit()
  {
    Assert.Equal(default, Unit.Value);
  }

  [Fact(DisplayName = "CompletedTask: it should return the unit value.")]
  public async Task Given_CompletedTask_When_Awaited_Then_ValueReturned()
  {
    Unit result = await Unit.CompletedTask;

    Assert.Equal(Unit.Value, result);
  }

  [Fact(DisplayName = "Equals: it should treat every unit as equal.")]
  public void Given_Units_When_Equals_Then_True()
  {
    Unit other = new();

    Assert.True(Unit.Value.Equals(other));
    Assert.True(Unit.Value.Equals((object)other));
    Assert.True(Unit.Value == other);
    Assert.False(Unit.Value != other);
  }

  [Fact(DisplayName = "Equals: it should reject null and other types.")]
  public void Given_OtherValue_When_Equals_Then_False()
  {
    Assert.False(Unit.Value.Equals(null));
    Assert.False(Unit.Value.Equals("()"));
    Assert.False(Unit.Value.Equals(0));
  }

  [Fact(DisplayName = "GetHashCode: it should return zero.")]
  public void Given_Unit_When_GetHashCode_Then_Zero()
  {
    Assert.Equal(0, Unit.Value.GetHashCode());
  }

  [Fact(DisplayName = "ToString: it should return empty parentheses.")]
  public void Given_Unit_When_ToString_Then_Parentheses()
  {
    Assert.Equal("()", Unit.Value.ToString());
  }
}
