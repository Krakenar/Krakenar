namespace Krakenar.Infrastructure.Passwords.Pbkdf2;

public static class Pbkdf2Constants
{
  public const int MinimumIterations = 1;
  public const int MaximumIterations = 10000000;

  public const int MinimumSaltLength = 16;
  public const int MaximumSaltLength = 128;

  public const int MinimumHashLength = 16;
  public const int MaximumHashLength = 128;
}
