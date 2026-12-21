namespace Krakenar.Core.Contents;

public sealed class IncompatibleContentLocaleException : ConflictException
{
  public IncompatibleContentLocaleException(ContentType contentType, string? language, string propertyName)
    : base(GetMessage(contentType))
  {
    Data["RealmId"] = contentType.RealmId?.ToGuid();
    Data["ContentTypeId"] = contentType.EntityId;
    Data["Language"] = language;
    Data["PropertyName"] = propertyName;
  }

  public static void ThrowIfNotCompatible(ContentType contentType, string? language, string propertyName)
  {
    if ((contentType.IsInvariant && !string.IsNullOrWhiteSpace(language)) || (!contentType.IsInvariant && string.IsNullOrWhiteSpace(language)))
    {
      throw new IncompatibleContentLocaleException(contentType, language, propertyName);
    }
  }

  private static string GetMessage(ContentType contentType) => contentType.IsInvariant
    ? "A locale cannot be specified for an invariant content type."
    : "A locale must be specified for a variant content type.";
}
