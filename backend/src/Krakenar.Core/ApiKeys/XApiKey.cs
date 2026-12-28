namespace Krakenar.Core.ApiKeys;

public sealed class XApiKey
{
  public const int EncodedLength = 69;
  public const int SecretLength = 256 / 8;
  private const string Prefix = "KK";
  private const char Separator = '.';

  public Guid ApiKeyId { get; }
  public string Secret { get; }

  public XApiKey(Guid apiKeyId, string secret)
  {
    byte[] bytes = Convert.FromBase64String(secret);
    if (bytes.Length != SecretLength)
    {
      throw new ArgumentException($"The secret must be {SecretLength} bytes encoded as Base64.", nameof(secret));
    }

    ApiKeyId = apiKeyId;
    Secret = secret;
  }

  public static XApiKey Decode(string value)
  {
    if (!HasPrefix(value))
    {
      throw new ArgumentException("The value is not a valid API key.", nameof(value));
    }

    string[] values = value.Split(Separator);
    Guid apiKeyId = StringHelper.Base64UrlToGuid(values[1]);
    string secret = StringHelper.Base64UrlToBase64(values[2]);
    return new XApiKey(apiKeyId, secret);
  }

  public static bool HasPrefix(string value)
  {
    string[] values = value.Split(Separator);
    return values.Length == 3 && values[0] == Prefix;
  }

  public override bool Equals(object? obj) => obj is XApiKey xApiKey && xApiKey.ApiKeyId == ApiKeyId && xApiKey.Secret == Secret;
  public override int GetHashCode() => HashCode.Combine(ApiKeyId, Secret);
  public override string ToString() => string.Join(Separator, Prefix, StringHelper.ToBase64Url(ApiKeyId), StringHelper.ToBase64Url(Secret));
}
