using Krakenar.Core;
using Krakenar.Core.Localization;
using Krakenar.Core.Localization.Events;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal sealed class LanguageEntityProjector : IProjector<LanguageId>
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public LanguageEntityProjector(IApplicationContext applicationContext, KrakenarContext database)
  {
    _applicationContext = applicationContext;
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

        language = new LanguageEntity(languageId, _applicationContext.RealmRowId, created);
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
}
