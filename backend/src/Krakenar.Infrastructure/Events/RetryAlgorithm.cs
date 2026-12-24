namespace Krakenar.Infrastructure.Events;

public enum RetryAlgorithm
{
  None = 0,
  Exponential = 1,
  Fixed = 2,
  Linear = 3,
  Random = 4
}
