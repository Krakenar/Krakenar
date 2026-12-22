namespace Krakenar.Core.Tokens;

public sealed class InvalidTokenException : UnauthorizedException
{
  public InvalidTokenException(Exception? innerException = null)
    : base("The specified token is not valid.", innerException)
  {
  }
}
