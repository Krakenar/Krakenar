namespace Krakenar.Contracts;

public static class Headers
{
  public const string ApiKey = "X-API-Key"; // TODO(fpion): replace with a Bearer scheme
  public const string Authorization = "Authorization";
  public const string Realm = "X-Realm";
  public const string Subject = "X-Subject";

  public const string UserAgent = "User-Agent";
  public const string SecureClientHintUserAgent = "sec-ch-ua";
  public const string SecureClientHintUserAgentMobile = "sec-ch-ua-mobile";
  public const string SecureClientHintUserAgentPlatform = "sec-ch-ua-platform";
}
