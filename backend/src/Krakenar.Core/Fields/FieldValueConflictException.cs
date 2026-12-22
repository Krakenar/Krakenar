using Krakenar.Core.Contents;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Localization;

namespace Krakenar.Core.Fields;

public sealed class FieldValueConflictException : ConflictException
{
  public FieldValueConflictException(ContentId contentId, LanguageId? languageId, IEnumerable<FieldConflictFailure> errors)
    : base("The specified field values are already used.")
  {
    Data["RealmId"] = contentId.RealmId?.ToGuid();
    Data["ContentId"] = contentId.EntityId;
    Data["LanguageId"] = languageId?.EntityId;
    Data["Errors"] = errors;
  }
}
