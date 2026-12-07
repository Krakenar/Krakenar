using Krakenar.Core.Realms;

namespace Krakenar.Core.Users;

public class UserIdentifier
{
  public int UserIdentifierId { get; private set; }

  public Realm? Realm { get; private set; }
  public int? RealmId { get; private set; }

  public User? User { get; private set; }
  public int UserId { get; private set; }

  public string Key { get; private set; } = string.Empty;
  public string Value { get; private set; } = string.Empty;

  public UserIdentifier(User user, CustomIdentifier customIdentifier)
  {
    Realm = user.Realm;
    RealmId = user.RealmId;

    User = user;
    UserId = user.UserId;

    Update(customIdentifier);
  }

  private UserIdentifier()
  {
  }

  public virtual void Update(CustomIdentifier customIdentifier)
  {
    Key = customIdentifier.Key.Value;
    Value = customIdentifier.Value;
  }

  public override bool Equals(object? obj) => obj is UserIdentifier identifier && identifier.UserIdentifierId == UserIdentifierId;
  public override int GetHashCode() => UserIdentifierId.GetHashCode();
  public override string ToString() => $"{base.ToString()} (UserIdentifierId={UserIdentifierId})";
}
