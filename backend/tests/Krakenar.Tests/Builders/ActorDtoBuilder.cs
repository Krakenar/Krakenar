using Bogus;
using Krakenar.Contracts.Actors;

namespace Krakenar.Builders;

public class ActorDtoBuilder
{
  private readonly Faker _faker = new();

  private ActorType _type = ActorType.User;
  private Guid _id;
  private bool _idSet;
  private Guid? _realmId;
  private bool _realmIdSet;
  private string? _displayName;
  private string? _emailAddress;
  private bool _emailAddressSet;
  private string? _pictureUrl;
  private bool _pictureUrlSet;

  public ActorDtoBuilder AsSystem()
  {
    _type = ActorType.System;
    return this;
  }

  public ActorDtoBuilder AsUser()
  {
    _type = ActorType.User;
    return this;
  }

  public ActorDtoBuilder AsApiKey()
  {
    _type = ActorType.ApiKey;
    return this;
  }

  public ActorDtoBuilder WithId(Guid id)
  {
    _id = id;
    _idSet = true;
    return this;
  }

  public ActorDtoBuilder WithRealmId(Guid? realmId)
  {
    _realmId = realmId;
    _realmIdSet = true;
    return this;
  }

  public ActorDtoBuilder WithDisplayName(string displayName)
  {
    _displayName = displayName;
    return this;
  }

  public ActorDtoBuilder WithEmailAddress(string? emailAddress)
  {
    _emailAddress = emailAddress;
    _emailAddressSet = true;
    return this;
  }

  public ActorDtoBuilder WithPictureUrl(string? pictureUrl)
  {
    _pictureUrl = pictureUrl;
    _pictureUrlSet = true;
    return this;
  }

  public ActorDto Build()
  {
    bool system = _type == ActorType.System;
    return new ActorDto
    {
      Type = _type,
      Id = _idSet ? _id : system ? Guid.Empty : Guid.NewGuid(),
      RealmId = _realmIdSet ? _realmId : null,
      DisplayName = _displayName ?? (system ? "System" : _faker.Person.FullName),
      EmailAddress = _emailAddressSet ? _emailAddress : system ? null : _faker.Person.Email,
      PictureUrl = _pictureUrlSet ? _pictureUrl : system ? null : _faker.Person.Avatar
    };
  }
}
