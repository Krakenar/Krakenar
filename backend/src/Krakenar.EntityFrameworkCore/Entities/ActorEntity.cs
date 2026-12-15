using Krakenar.Contracts.Actors;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class ActorEntity
{
  public int ActorId { get; private set; }
  public string Key { get; private set; } = string.Empty;

  public RealmEntity? Realm { get; private set; }
  public int? RealmId { get; private set; }

  public Guid Id { get; private set; }
  public ActorType Type { get; private set; }
  public bool IsDeleted { get; private set; }

  public string DisplayName { get; private set; } = string.Empty;
  public string? EmailAddress { get; private set; }
  public string? PictureUrl { get; private set; }

  public ActorEntity(UserEntity user)
  {
    Key = user.StreamId;

    Realm = user.Realm;
    RealmId = user.RealmId;

    Id = user.Id;
    Type = ActorType.User;

    Update(user);
  }

  private ActorEntity()
  {
  }

  public void Delete()
  {
    IsDeleted = true;
  }

  public void Update(UserEntity user)
  {
    DisplayName = user.FullName ?? user.UniqueName;
    EmailAddress = user.EmailAddress;
    PictureUrl = user.Picture;
  }

  public override bool Equals(object? obj) => obj is ActorEntity actor && actor.Key == Key;
  public override int GetHashCode() => Key.GetHashCode();
  public override string ToString()
  {
    StringBuilder value = new();
    value.Append(DisplayName);
    if (EmailAddress is not null)
    {
      value.Append(" <").Append(EmailAddress).Append('>');
    }
    value.Append(" (").Append(Type).Append(".Id=").Append(Id).Append(')');
    return value.ToString();
  }
}
