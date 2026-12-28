namespace Krakenar.Core.Sessions;

public sealed class RefreshToken
{
  public const int EncodedLength = 69;
  public const int SecretLength = 256 / 8;
  private const string Prefix = "RT";
  private const char Separator = '.';

  public Guid SessionId { get; }
  public string Secret { get; }

  public RefreshToken(Guid sessionId, string secret)
  {
    byte[] bytes = Convert.FromBase64String(secret);
    if (bytes.Length != SecretLength)
    {
      throw new ArgumentException($"The secret must be {SecretLength} bytes encoded as Base64.", nameof(secret));
    }

    SessionId = sessionId;
    Secret = secret;
  }

  public static RefreshToken Decode(string value)
  {
    string[] values = value.Split('.');
    if (values.Length != 3 || values[0] != Prefix)
    {
      throw new ArgumentException("The value is not a valid refresh token.", nameof(value));
    }

    Guid sessionId = StringHelper.Base64UrlToGuid(values[1]);
    string secret = StringHelper.Base64UrlToBase64(values[2]);
    return new RefreshToken(sessionId, secret);
  }

  public override bool Equals(object? obj) => obj is RefreshToken token && token.SessionId == SessionId && token.Secret == Secret;
  public override int GetHashCode() => HashCode.Combine(SessionId, Secret);
  public override string ToString() => string.Join(Separator, Prefix, StringHelper.ToBase64Url(SessionId), StringHelper.ToBase64Url(Secret));
}
