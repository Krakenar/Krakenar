namespace Krakenar.Infrastructure.Passwords;

public sealed class PasswordStrategyNotSupportedException : NotSupportedException
{
  public PasswordStrategyNotSupportedException(string attemptedStrategy)
    : base("The specified password strategy is not supported.")
  {
    Data["AttemptedStrategy"] = attemptedStrategy;
  }
}
