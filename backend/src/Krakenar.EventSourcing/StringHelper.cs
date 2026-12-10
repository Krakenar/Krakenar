namespace Krakenar.EventSourcing;

public static class StringHelper
{
  public static byte[] Base64UrlToBytes(string value) => Base64Url.DecodeFromChars(value);
  public static string Base64UrlToBase64(string value) => Convert.ToBase64String(Base64UrlToBytes(value));
  public static Guid Base64UrlToGuid(string value) => new(Base64UrlToBytes(value));

  public static string ToBase64Url(Guid guid) => ToBase64Url(guid.ToByteArray());
  public static string ToBase64Url(string base64) => ToBase64Url(Convert.FromBase64String(base64));
  public static string ToBase64Url(byte[] bytes) => Base64Url.EncodeToString(bytes);
}
