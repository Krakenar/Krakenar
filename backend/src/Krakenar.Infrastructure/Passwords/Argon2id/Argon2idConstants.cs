namespace Krakenar.Infrastructure.Passwords.Argon2id;

public static class Argon2idConstants
{
  public const int MinimumDegreeOfParallelism = 1;
  public const int MaximumDegreeOfParallelism = 16;

  public const int MinimumMemorySize = 8;
  public const int MaximumMemorySize = 262144;

  public const int MinimumIterations = 1;
  public const int MaximumIterations = 20;

  public const int MinimumSaltLength = 16;
  public const int MaximumSaltLength = 128;

  public const int MinimumHashLength = 16;
  public const int MaximumHashLength = 128;
}
