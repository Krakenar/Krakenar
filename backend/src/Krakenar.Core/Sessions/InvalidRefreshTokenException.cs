namespace Krakenar.Core.Sessions;

public sealed class InvalidRefreshTokenException : UnauthorizedException
{
  public InvalidRefreshTokenException(Exception? innerException = null)
    : base("The specified value is not a valid refresh token.", innerException)
  {
  }
}
