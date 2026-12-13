namespace Krakenar.Infrastructure.Passwords;

[Trait(Traits.Category, Categories.Unit)]
public class PasswordStrategyNotSupportedExceptionTests
{
  [Fact(DisplayName = "ctor: it should set AttemptedStrategy.")]
  public void Given_StrategyKey_When_Constructed_Then_DataSet()
  {
    PasswordStrategyNotSupportedException exception = new("Argon2");

    Assert.Equal("Argon2", exception.Data["AttemptedStrategy"]);
    Assert.Contains("not supported", exception.Message, StringComparison.OrdinalIgnoreCase);
  }
}