using Krakenar.Core;
using Krakenar.Core.Localization;
using Krakenar.Core.Localization.Events;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal sealed class LanguageEntityProjector : IProjector<LanguageId>
{
  private readonly KrakenarContext _database;

  public LanguageEntityProjector(KrakenarContext database)
  {
    _database = database;
  }

  public async Task ProjectAsync(LanguageId languageId, IEnumerable<DomainEvent> changes, CancellationToken cancellationToken)
  {
    LanguageEntity? language = await _database.Languages.SingleOrDefaultAsync(x => x.StreamId == languageId.Value, cancellationToken);
    foreach (DomainEvent change in changes.OrderBy(change => change.Version))
    {
      long expectedVersion = change.Version - 1;

      if (change is LanguageCreated created)
      {
        if (language is not null)
        {
          throw new InvalidStreamVersionException(language, expectedVersion);
        }

        int? realmRowId = await FindRealmRowIdAsync(languageId, cancellationToken);

        language = new LanguageEntity(languageId, realmRowId, created);
        _database.Languages.Add(language);
      }
      else if (language is null)
      {
        throw new InvalidStreamVersionException(languageId.Value, expectedVersion);
      }
      else if (language.Version != expectedVersion)
      {
        throw new InvalidStreamVersionException(language, expectedVersion);
      }
      else
      {
        switch (change)
        {
          case LanguageDeleted:
            _database.Languages.Remove(language);
            break;
          case LanguageDefaultChanged defaultChanged:
            language.Apply(defaultChanged);
            break;
          case LanguageLocaleChanged localeChanged:
            language.Apply(localeChanged);
            break;
          case LanguageTranslationsUpdated translationsUpdated:
            language.Apply(translationsUpdated);
            break;
          default:
            throw new EventNotSupportedException<LanguageEntity>(change);
        }
      }
    }
  }

  private async Task<int?> FindRealmRowIdAsync(LanguageId languageId, CancellationToken cancellationToken)
  {
    if (languageId.RealmId is null)
    {
      return null;
    }

    return await _database.Realms
      .Where(x => x.StreamId == languageId.RealmId.Value)
      .Select(x => (int?)x.RealmId)
      .SingleOrDefaultAsync(cancellationToken)
      ?? throw new InvalidOperationException($"The realm entity 'StreamId={languageId.RealmId}' was not found.");
  }
}
