namespace Krakenar.Core.ApiKeys;

public sealed class IncorrectApiKeySecretException : UnauthorizedException
{
  public IncorrectApiKeySecretException(ApiKey apiKey)
    : base("The specified secret did not match the API key.")
  {
    Data["RealmId"] = apiKey.RealmId?.ToGuid();
    Data["ApiKeyId"] = apiKey.EntityId;
  }
}
