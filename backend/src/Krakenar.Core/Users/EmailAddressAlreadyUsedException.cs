namespace Krakenar.Core.Users;

public sealed class EmailAddressAlreadyUsedException : ConflictException
{
  public EmailAddressAlreadyUsedException(User user, IEnumerable<UserId> conflictIds)
    : base("The specified email address is already used.")
  {
    if (user.Email is null)
    {
      throw new ArgumentException("The email is required.", nameof(user));
    }

    foreach (UserId conflictId in conflictIds)
    {
      RealmMismatchException.ThrowIfMismatch(user, conflictId);
    }

    Data["RealmId"] = user.RealmId?.ToGuid();
    Data["UserId"] = user.EntityId;
    Data["ConflictIds"] = conflictIds.Select(conflictId => conflictId.EntityId).Distinct().OrderBy(id => id);
    Data["AttemptedValue"] = user.Email.Address;
    Data["PropertyName"] = nameof(User.Email);
  }
}
