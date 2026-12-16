namespace Krakenar.Core;

public abstract class UnauthorizedException : Exception
{
  public UnauthorizedException(string? message = null, Exception? innerException = null)
    : base(message, innerException)
  {
  }
}
