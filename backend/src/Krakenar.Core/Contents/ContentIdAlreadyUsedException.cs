namespace Krakenar.Core.Contents;

public sealed class ContentIdAlreadyUsedException : ConflictException
{
  public ContentIdAlreadyUsedException(ContentId contentId, string propertyName)
    : base("The content identifier is already used.")
  {
    Data["RealmId"] = contentId.RealmId?.ToGuid();
    Data["ContentId"] = contentId.EntityId;
    Data["PropertyName"] = propertyName;
  }
}
