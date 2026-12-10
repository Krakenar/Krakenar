using Krakenar.Contracts;
using Krakenar.Core.Settings;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Realms.Events;

public sealed record RealmUpdated(
  Optional<DisplayName>? DisplayName,
  Optional<Description>? Description,
  Optional<Url>? Url,
  UniqueNameSettings? UniqueNameSettings,
  PasswordSettings? PasswordSettings,
  bool? RequireUniqueEmail,
  bool? RequireConfirmedAccount,
  IReadOnlyDictionary<Identifier, CustomAttributeValue>? CustomAttributes) : DomainEvent
{
  [JsonIgnore]
  public bool HasChanges => DisplayName is not null || Description is not null || Url is not null
    || UniqueNameSettings is not null || PasswordSettings is not null || RequireUniqueEmail.HasValue || RequireConfirmedAccount.HasValue
    || CustomAttributes is not null;
}
