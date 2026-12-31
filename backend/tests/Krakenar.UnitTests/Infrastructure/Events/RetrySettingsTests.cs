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
    Assert.Equal(0, settings.Jitter);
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
      Jitter = 0.25,
      MaximumAttempts = 3,
      MaximumDelay = 1500
    };

    Assert.Equal(RetryAlgorithm.Exponential, settings.Algorithm);
    Assert.Equal(250, settings.Delay);
    Assert.Equal(2, settings.ExponentialBase);
    Assert.Equal(0.25, settings.Jitter);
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

  [Fact(DisplayName = "CalculateDelay: it should throw ArgumentOutOfRangeException when the attempt is not positive.")]
  public void Given_ZeroAttempt_When_CalculateDelay_Then_ArgumentOutOfRangeException()
  {
    RetrySettings settings = new() { Algorithm = RetryAlgorithm.Fixed, Delay = 100 };

    Assert.Throws<ArgumentOutOfRangeException>(() => settings.CalculateDelay(0));
  }

  [Fact(DisplayName = "CalculateDelay: it should not retry when the algorithm is None.")]
  public void Given_NoneAlgorithm_When_CalculateDelay_Then_Null()
  {
    Assert.Null(new RetrySettings().CalculateDelay(1));
  }

  [Theory(DisplayName = "CalculateDelay: it should stop retrying once the maximum attempt count is reached.")]
  [InlineData(3, false)]
  [InlineData(4, true)]
  [InlineData(5, true)]
  public void Given_MaximumAttempts_When_CalculateDelay_Then_NullAtLimit(int attempt, bool expectNull)
  {
    RetrySettings settings = new() { Algorithm = RetryAlgorithm.Fixed, Delay = 100, MaximumAttempts = 4 };

    TimeSpan? delay = settings.CalculateDelay(attempt);

    Assert.Equal(expectNull, delay is null);
  }

  [Theory(DisplayName = "CalculateDelay: it should compute exponential delays capped by the maximum delay when there is no jitter.")]
  [InlineData(1, 100)]
  [InlineData(2, 200)]
  [InlineData(3, 400)]
  [InlineData(4, 500)]
  public void Given_ExponentialWithoutJitter_When_CalculateDelay_Then_DeterministicDelay(int attempt, int expectedMilliseconds)
  {
    RetrySettings settings = new() { Algorithm = RetryAlgorithm.Exponential, Delay = 100, ExponentialBase = 2, MaximumDelay = 500 };

    Assert.Equal(TimeSpan.FromMilliseconds(expectedMilliseconds), settings.CalculateDelay(attempt));
  }

  [Theory(DisplayName = "CalculateDelay: it should keep jittered delays within (1 - Jitter) and 1 times the capped delay.")]
  [InlineData(1, 100)]
  [InlineData(3, 400)]
  [InlineData(10, 500)]
  public void Given_Jitter_When_CalculateDelay_Then_DelayWithinBounds(int attempt, int cappedMilliseconds)
  {
    RetrySettings settings = new() { Algorithm = RetryAlgorithm.Exponential, Delay = 100, ExponentialBase = 2, MaximumDelay = 500, Jitter = 0.2 };
    Random random = new(42);

    for (int i = 0; i < 1000; i++)
    {
      TimeSpan delay = Assert.NotNull(settings.CalculateDelay(attempt, random));
      Assert.InRange(delay.TotalMilliseconds, cappedMilliseconds * 0.8, cappedMilliseconds);
    }
  }

  [Fact(DisplayName = "CalculateDelay: it should spread delays capped by the maximum delay so that workers do not retry together.")]
  public void Given_JitterAtMaximumDelay_When_CalculateDelay_Then_DelaysDiffer()
  {
    RetrySettings settings = new() { Algorithm = RetryAlgorithm.Exponential, Delay = 30000, ExponentialBase = 2, MaximumDelay = 1800000, Jitter = 0.2 };
    Random random = new(42);

    HashSet<TimeSpan> delays = [];
    for (int i = 0; i < 100; i++)
    {
      delays.Add(Assert.NotNull(settings.CalculateDelay(9, random)));
    }

    Assert.True(delays.Count > 90);
  }
}
