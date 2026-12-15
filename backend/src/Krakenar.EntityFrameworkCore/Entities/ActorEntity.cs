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

  public ActorEntity(ApiKeyEntity apiKey)
  {
    Key = apiKey.StreamId;

    Realm = apiKey.Realm;
    RealmId = apiKey.RealmId;

    Id = apiKey.Id;
    Type = ActorType.ApiKey;

    Update(apiKey);
  }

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

  public void Update(ApiKeyEntity apiKey)
  {
    if (Type != ActorType.ApiKey)
    {
      throw new ArgumentException($"The actor ({this}) has the type '{Type}'. It cannot be updated from the API key '{apiKey}'.", nameof(apiKey));
    }

    DisplayName = apiKey.DisplayName;
  }

  public void Update(UserEntity user)
  {
    if (Type != ActorType.User)
    {
      throw new ArgumentException($"The actor ({this}) has the type '{Type}'. It cannot be updated from the user '{user}'.", nameof(user));
    }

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
