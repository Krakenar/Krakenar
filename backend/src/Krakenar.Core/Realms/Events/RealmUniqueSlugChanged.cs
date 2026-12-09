namespace Krakenar.Core.Realms.Events;

public sealed class RealmUniqueSlugChanged : HistoryEvent
{
  public Change<string> UniqueSlug { get; }

  public RealmUniqueSlugChanged(Change<string> uniqueSlug)
  {
    UniqueSlug = uniqueSlug;
  }
}
