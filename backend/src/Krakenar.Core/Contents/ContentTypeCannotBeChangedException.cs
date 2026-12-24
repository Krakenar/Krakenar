namespace Krakenar.Core.Contents;

public sealed class ContentTypeCannotBeChangedException : ConflictException
{
  public ContentTypeCannotBeChangedException(Content content, ContentType attemptedContentType)
    : base("The content type of an existing content cannot be changed.")
  {
    Data["RealmId"] = content.RealmId?.ToGuid();
    Data["ContentId"] = content.EntityId;
    Data["ExpectedContentTypeId"] = content.ContentTypeId.EntityId;
    Data["AttemptedContentTypeId"] = attemptedContentType.EntityId;
    Data["PropertyName"] = "ContentType";
  }
}
