namespace Krakenar.Core;

public abstract class ConflictException : Exception
{
  public ConflictException(string? message = null, Exception? innerException = null)
    : base(message, innerException)
  {
  }
}
