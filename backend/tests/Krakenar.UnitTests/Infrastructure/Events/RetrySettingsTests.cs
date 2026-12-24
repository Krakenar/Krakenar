namespace Krakenar.Infrastructure.Events;

[Trait(Traits.Category, Categories.Unit)]
public class RetrySettingsTests
{
  [Fact(DisplayName = "ctor: it should use the default retry settings.")]
  public void Given_DefaultConstructor_When_Constructed_Then_Defaults()
  {
    RetrySettings settings = new();

    Assert.Equal(RetryAlgorithm.None, settings.Algorithm);
    Assert.Equal(0, settings.Delay);
    Assert.Equal(0, settings.ExponentialBase);
    Assert.Equal(0, settings.RandomVariation);
    Assert.Null(settings.MaximumAttempts);
  }

  [Fact(DisplayName = "ctor: it should keep the assigned retry values.")]
  public void Given_AssignedValues_When_Constructed_Then_ValuesSet()
  {
    RetrySettings settings = new()
    {
      Algorithm = RetryAlgorithm.Exponential,
      Delay = 250,
      ExponentialBase = 2,
      RandomVariation = 25,
      MaximumAttempts = 3
    };

    Assert.Equal(RetryAlgorithm.Exponential, settings.Algorithm);
    Assert.Equal(250, settings.Delay);
    Assert.Equal(2, settings.ExponentialBase);
    Assert.Equal(25, settings.RandomVariation);
    Assert.Equal(3, settings.MaximumAttempts);
  }

  [Fact(DisplayName = "Equals: it should treat retry settings with the same values as equal.")]
  public void Given_SameValues_When_Equals_Then_True()
  {
    RetrySettings left = new() { Algorithm = RetryAlgorithm.Fixed, Delay = 100, MaximumAttempts = 2 };
    RetrySettings right = new() { Algorithm = RetryAlgorithm.Fixed, Delay = 100, MaximumAttempts = 2 };

    Assert.Equal(left, right);
  }

  [Fact(DisplayName = "Equals: it should treat retry settings with different values as different.")]
  public void Given_DifferentValues_When_Equals_Then_False()
  {
    RetrySettings left = new() { Algorithm = RetryAlgorithm.Fixed, Delay = 100, MaximumAttempts = 2 };
    RetrySettings right = new() { Algorithm = RetryAlgorithm.Fixed, Delay = 100, MaximumAttempts = 3 };

    Assert.NotEqual(left, right);
  }
}
