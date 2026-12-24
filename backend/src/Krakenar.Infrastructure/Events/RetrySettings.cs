namespace Krakenar.Infrastructure.Events;

public record RetrySettings
{
  public RetryAlgorithm Algorithm { get; set; }
  public int Delay { get; set; }
  public int ExponentialBase { get; set; }
  public int RandomVariation { get; set; }

  public int? MaximumAttempts { get; set; }
}
