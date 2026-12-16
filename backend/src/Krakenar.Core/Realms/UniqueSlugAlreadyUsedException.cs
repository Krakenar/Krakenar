namespace Krakenar.Core.Realms;

public sealed class UniqueSlugAlreadyUsedException : ConflictException
{
  public UniqueSlugAlreadyUsedException(Realm realm, RealmId conflictId)
    : base("The specified unique slug is already used.")
  {
    Data["RealmId"] = realm.Id.ToGuid();
    Data["ConflictId"] = conflictId.ToGuid();
    Data["AttemptedValue"] = realm.UniqueSlug.Value;
    Data["PropertyName"] = nameof(Realm.UniqueSlug);
  }
}
