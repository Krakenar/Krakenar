namespace Krakenar.Core.ApiKeys;

public sealed class ApiKeyNotFoundException : Exception
{
  public ApiKeyNotFoundException(ApiKeyId apiKeyId)
    : base("The specified API key was not found.")
  {
    Data["RealmId"] = apiKeyId.RealmId?.ToGuid();
    Data["ApiKeyId"] = apiKeyId.EntityId;
  }
}
