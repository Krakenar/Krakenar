namespace Krakenar.Core.Localization;

public sealed class CannotDeleteDefaultLanguageException : ConflictException
{
  public CannotDeleteDefaultLanguageException(Language language)
    : base("The default language cannot be deleted.")
  {
    Data["RealmId"] = language.RealmId?.ToGuid();
    Data["LanguageId"] = language.EntityId;
  }
}
