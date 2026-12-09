namespace Krakenar.Core.Roles.Events;

public sealed class RoleUpdated : HistoryEvent
{
  public Change<string>? DisplayName { get; set; }
  public Change<string>? Description { get; set; }

  public Change<IReadOnlyDictionary<string, string>>? CustomAttributes { get; set; }

  [JsonIgnore]
  public bool HasChanges => DisplayName is not null || Description is not null
    || CustomAttributes is not null;
}
