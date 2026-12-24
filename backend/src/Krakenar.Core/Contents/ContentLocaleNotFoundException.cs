using Krakenar.Core.Localization;

namespace Krakenar.Core.Contents;

public sealed class ContentLocaleNotFoundException : NotFoundException
{
  public ContentLocaleNotFoundException(Content content, LanguageId languageId)
    : base("The specified content locale was not found.")
  {
    Data["RealmId"] = content.RealmId?.ToGuid();
    Data["ContentId"] = content.EntityId;
    Data["LanguageId"] = languageId.EntityId;
    Data["AttemptedValue"] = languageId.EntityId.ToString();
    Data["PropertyName"] = "Language";
  }
}
