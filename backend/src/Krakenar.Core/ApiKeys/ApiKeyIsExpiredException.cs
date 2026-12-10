namespace Krakenar.Core.ApiKeys;

public sealed class ApiKeyIsExpiredException : Exception
{
  public ApiKeyIsExpiredException(ApiKey apiKey)
    : base("The specified API key is expired.")
  {
    Data["RealmId"] = apiKey.RealmId?.ToGuid();
    Data["ApiKeyId"] = apiKey.EntityId;
    Data["ExpiresOn"] = apiKey.ExpiresOn;
  }
}
