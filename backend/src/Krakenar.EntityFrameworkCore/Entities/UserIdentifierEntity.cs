using Krakenar.Core.Users.Events;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class UserIdentifierEntity
{
  public int UserIdentifierId { get; private set; }

  public RealmEntity? Realm { get; private set; }
  public int? RealmId { get; private set; }

  public UserEntity? User { get; private set; }
  public int UserId { get; private set; }

  public string Key { get; private set; } = string.Empty;
  public string Value { get; private set; } = string.Empty;

  public UserIdentifierEntity(UserEntity user, UserIdentifierChanged @event)
  {
    Realm = user.Realm;
    RealmId = user.RealmId;

    User = user;
    UserId = user.UserId;

    Key = @event.Key.Value;

    Apply(@event);
  }

  private UserIdentifierEntity()
  {
  }

  public void Apply(UserIdentifierChanged @event)
  {
    Value = @event.Value.Value;
  }

  public override bool Equals(object? obj) => obj is UserIdentifierEntity identifier && identifier.UserIdentifierId == UserIdentifierId;
  public override int GetHashCode() => UserIdentifierId.GetHashCode();
  public override string ToString() => $"{Key}={Value} | {base.ToString()} (UserIdentifierId={UserIdentifierId})";
}
