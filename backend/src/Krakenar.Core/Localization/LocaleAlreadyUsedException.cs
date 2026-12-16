namespace Krakenar.Core.Localization;

public sealed class LocaleAlreadyUsedException : ConflictException
{
  public LocaleAlreadyUsedException(Language language, LanguageId conflictId)
    : base("The specified locale is already used.")
  {
    RealmMismatchException.ThrowIfMismatch(language, conflictId);

    Data["RealmId"] = language.RealmId?.ToGuid();
    Data["LanguageId"] = language.EntityId;
    Data["ConflictId"] = conflictId.EntityId;
    Data["AttemptedValue"] = language.Locale.Code;
    Data["PropertyName"] = nameof(language.Locale);
  }
}
