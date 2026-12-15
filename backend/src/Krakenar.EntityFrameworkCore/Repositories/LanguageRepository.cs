using Krakenar.Core;
using Krakenar.Core.Localization;
using Krakenar.EntityFrameworkCore.Projectors;
using Krakenar.EntityFrameworkCore.Queriers;
using Krakenar.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Repositories;

internal sealed class LanguageRepository : Repository, ILanguageRepository
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;
  private readonly IEnumerable<IProjector<LanguageId>> _projectors;

  public LanguageRepository(
    IApplicationContext applicationContext,
    KrakenarContext database,
    IEventStore eventStore,
    IEnumerable<IProjector<LanguageId>> projectors) : base(eventStore)
  {
    _applicationContext = applicationContext;
    _database = database;
    _projectors = projectors;
  }

  public async Task<Language?> LoadAsync(LanguageId id, CancellationToken cancellationToken)
  {
    return await LoadAsync<Language>(id.StreamId, cancellationToken);
  }
  public async Task<Language?> LoadAsync(string locale, CancellationToken cancellationToken)
  {
    string? streamId = await _database.Languages
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.CodeNormalized == Locale.Normalize(locale))
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : await LoadAsync(new LanguageId(streamId), cancellationToken);
  }
  public async Task<IReadOnlyCollection<Language>> LoadAsync(IEnumerable<LanguageId> ids, CancellationToken cancellationToken)
  {
    return await LoadAsync<Language>(ids.Select(id => id.StreamId), cancellationToken);
  }
  public async Task<IReadOnlyCollection<Language>> LoadAsync(IEnumerable<string> locales, CancellationToken cancellationToken)
  {
    HashSet<string> codes = locales.Select(Locale.Normalize).ToHashSet();
    string[] streamIds = await _database.Languages
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => codes.Contains(x.CodeNormalized))
      .Select(x => x.StreamId)
      .ToArrayAsync(cancellationToken);
    return await LoadAsync(streamIds.Select(streamId => new LanguageId(streamId)), cancellationToken);
  }
  public async Task<Language> LoadDefaultAsync(CancellationToken cancellationToken)
  {
    string streamId = await _database.Languages
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.IsDefault)
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken)
      ?? throw new InvalidOperationException($"The default language for realm 'Id={_applicationContext.RealmId?.Value ?? "<null>"}' could not be found.");
    return await LoadAsync(new LanguageId(streamId), cancellationToken)
      ?? throw new InvalidOperationException($"The default language stream 'StreamId={streamId}' could not be loaded.");
  }

  public async Task SaveAsync(Language language, CancellationToken cancellationToken)
  {
    await SaveAsync([language], cancellationToken);
  }
  public async Task SaveAsync(IEnumerable<Language> languages, CancellationToken cancellationToken)
  {
    foreach (Language language in languages)
    {
      if (language.HasChanges)
      {
        EventStore.Append(language.StreamId, language.Changes);

        foreach (IProjector<LanguageId> projector in _projectors)
        {
          await projector.ProjectAsync(language.Id, language.Changes, cancellationToken);
        }
      }
    }

    await _database.SaveChangesAsync(cancellationToken);

    foreach (Language language in languages)
    {
      language.ClearChanges();
    }
  }
}
