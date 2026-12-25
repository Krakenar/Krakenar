namespace Krakenar.Core;

public static class KrakenarActivitySource
{
  public const string Name = "Krakenar";

  public static ActivitySource Instance { get; } = new(Name);
}
