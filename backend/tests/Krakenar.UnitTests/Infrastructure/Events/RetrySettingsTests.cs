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
    Assert.Null(settings.MaximumDelay);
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
      MaximumAttempts = 3,
      MaximumDelay = 1500
    };

    Assert.Equal(RetryAlgorithm.Exponential, settings.Algorithm);
    Assert.Equal(250, settings.Delay);
    Assert.Equal(2, settings.ExponentialBase);
    Assert.Equal(25, settings.RandomVariation);
    Assert.Equal(3, settings.MaximumAttempts);
    Assert.Equal(1500, settings.MaximumDelay);
  }

  [Fact(DisplayName = "Equals: it should treat retry settings with the same values as equal.")]
  public void Given_SameValues_When_Equals_Then_True()
  {
    RetrySettings left = new() { Algorithm = RetryAlgorithm.Fixed, Delay = 100, MaximumAttempts = 2, MaximumDelay = 200 };
    RetrySettings right = new() { Algorithm = RetryAlgorithm.Fixed, Delay = 100, MaximumAttempts = 2, MaximumDelay = 200 };

    Assert.Equal(left, right);
  }

  [Fact(DisplayName = "Equals: it should treat retry settings with different maximum delays as different.")]
  public void Given_DifferentMaximumDelay_When_Equals_Then_False()
  {
    RetrySettings left = new() { Algorithm = RetryAlgorithm.Fixed, Delay = 100, MaximumAttempts = 2, MaximumDelay = 200 };
    RetrySettings right = new() { Algorithm = RetryAlgorithm.Fixed, Delay = 100, MaximumAttempts = 2, MaximumDelay = 300 };

    Assert.NotEqual(left, right);
  }

  [Fact(DisplayName = "Equals: it should treat retry settings with different maximum attempts as different.")]
  public void Given_DifferentMaximumAttempts_When_Equals_Then_False()
  {
    RetrySettings left = new() { Algorithm = RetryAlgorithm.Fixed, Delay = 100, MaximumAttempts = 2, MaximumDelay = 200 };
    RetrySettings right = new() { Algorithm = RetryAlgorithm.Fixed, Delay = 100, MaximumAttempts = 3, MaximumDelay = 200 };

    Assert.NotEqual(left, right);
  }
}
