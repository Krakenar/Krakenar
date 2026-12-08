namespace Krakenar.Core.Sessions;

public sealed class InvalidRefreshTokenException : Exception
{
  public InvalidRefreshTokenException(string refreshToken, string propertyName, Exception? innerException = null)
    : base("The specified value is not a valid refresh token.", innerException)
  {
    Data["RefreshToken"] = refreshToken;
    Data["PropertyName"] = propertyName;
  }
}
