namespace Krakenar.Core.ApiKeys;

public sealed class InvalidXApiKeyException : UnauthorizedException
{
  public InvalidXApiKeyException(Exception? innerException = null)
    : base("The specified API key is not valid.", innerException)
  {
  }
}
