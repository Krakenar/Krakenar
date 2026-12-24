using Krakenar.Core.Localization;

namespace Krakenar.Core.Contents;

public sealed class ContentUniqueNameAlreadyUsedException : ConflictException
{
  public ContentUniqueNameAlreadyUsedException(Content content, ContentStatus status, LanguageId? languageId, ContentId conflictId, UniqueName uniqueName)
    : base("The specified content unique name is already used.")
  {
    RealmMismatchException.ThrowIfMismatch(content, conflictId);

    Data["RealmId"] = content.RealmId?.ToGuid();
    Data["ContentTypeId"] = content.ContentTypeId.EntityId;
    Data["ContentId"] = content.EntityId;
    Data["ContentStatus"] = status;
    Data["LanguageId"] = languageId?.EntityId;
    Data["ConflictId"] = conflictId.EntityId;
    Data["AttemptedValue"] = uniqueName.Value;
    Data["PropertyName"] = nameof(ContentLocale.UniqueName);
  }
}
