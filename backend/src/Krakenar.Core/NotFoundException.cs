namespace Krakenar.Core;

public abstract class NotFoundException : Exception
{
  public NotFoundException(string? message = null, Exception? innerException = null)
    : base(message, innerException)
  {
  }
}
