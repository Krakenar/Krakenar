using Krakenar.Contracts;
using Krakenar.Core.Localization;
using Krakenar.EventSourcing;
using TimeZone = Krakenar.Core.Localization.TimeZone;

namespace Krakenar.Core.Users.Events;

public sealed record UserUpdated(
  Optional<PersonName>? FirstName,
  Optional<PersonName>? MiddleName,
  Optional<PersonName>? LastName,
  Optional<PersonName>? Nickname,
  Optional<Birthdate>? Birthdate,
  Optional<Gender>? Gender,
  Optional<Locale>? Locale,
  Optional<TimeZone>? TimeZone,
  Optional<Url>? Picture,
  Optional<Url>? Profile,
  Optional<Url>? Website,
  IReadOnlyDictionary<Identifier, CustomAttributeValue>? CustomAttributes) : DomainEvent
{
  [JsonIgnore]
  public bool HasChanges => FirstName is not null || MiddleName is not null || LastName is not null || Nickname is not null
    || Birthdate is not null || Gender is not null || Locale is not null || TimeZone is not null
    || Picture is not null || Profile is not null || Website is not null
    || CustomAttributes is not null;
}
