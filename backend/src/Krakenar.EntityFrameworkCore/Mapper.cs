using Krakenar.Contracts;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Roles;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.EntityFrameworkCore.Entities;
using Logitar;

namespace Krakenar.EntityFrameworkCore;

internal class Mapper
{
  private readonly Dictionary<ActorId, ActorDto> _actors = [];
  private readonly ActorDto _system = new();

  public Mapper()
  {
  }

  public Mapper(IEnumerable<KeyValuePair<ActorId, ActorDto>> actors)
  {
    foreach (KeyValuePair<ActorId, ActorDto> actor in actors)
    {
      _actors[actor.Key] = actor.Value;
    }
    _actors[ActorId.System] = _system;
  }

  public RealmDto ToRealm(RealmEntity source)
  {
    RealmDto destination = new()
    {
      UniqueSlug = source.UniqueSlug,
      DisplayName = source.DisplayName,
      Description = source.Description,
      Url = source.Url,
      SigningKeyChangedBy = FindActor(source.SigningKeyChangedBy),
      SigningKeyChangedOn = source.SigningKeyChangedOn.AsUniversalTime(),
      RequireUniqueEmail = source.RequireUniqueEmail,
      RequireConfirmedAccount = source.RequireConfirmedAccount
    };
    destination.UniqueNameSettings.AllowedCharacters = source.AllowedUniqueNameCharacters;
    destination.PasswordSettings.RequiredLength = source.RequiredPasswordLength;
    destination.PasswordSettings.RequiredUniqueChars = source.RequiredPasswordUniqueChars;
    destination.PasswordSettings.RequireNonAlphanumeric = source.PasswordsRequireNonAlphanumeric;
    destination.PasswordSettings.RequireLowercase = source.PasswordsRequireLowercase;
    destination.PasswordSettings.RequireUppercase = source.PasswordsRequireUppercase;
    destination.PasswordSettings.RequireDigit = source.PasswordsRequireDigit;
    destination.PasswordSettings.HashingStrategy = source.PasswordHashingStrategy;
    destination.CustomAttributes.AddRange(CustomAttributesHelper.Deserialize(source.CustomAttributes));

    MapAggregate(source, destination);

    return destination;
  }

  public RoleDto ToRole(RoleEntity source)
  {
    RoleDto destination = new()
    {
      Realm = source.Realm is null ? null : ToRealm(source.Realm),
      UniqueName = source.UniqueName,
      DisplayName = source.DisplayName,
      Description = source.Description
    };
    destination.CustomAttributes.AddRange(CustomAttributesHelper.Deserialize(source.CustomAttributes));

    MapAggregate(source, destination);

    return destination;
  }

  private void MapAggregate(AggregateEntity source, IAggregateDto destination)
  {
    destination.Id = EntityKey.Parse(source.StreamId).Id;
    destination.Version = source.Version;

    destination.CreatedBy = FindActor(source.CreatedBy);
    destination.CreatedOn = source.CreatedOn.AsUniversalTime();

    destination.UpdatedBy = FindActor(source.UpdatedBy);
    destination.UpdatedOn = source.UpdatedOn.AsUniversalTime();
  }

  private ActorDto FindActor(string? value) => FindActor(value is null ? null : new ActorId(value));
  private ActorDto FindActor(ActorId? id) => TryFindActor(id) ?? _system;
  private ActorDto? TryFindActor(string? value) => TryFindActor(value is null ? null : new ActorId(value));
  private ActorDto? TryFindActor(ActorId? id) => id is null ? null : _actors.GetValueOrDefault(id);
}
