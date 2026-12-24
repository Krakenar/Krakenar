using Krakenar.Core.Localization.Events;

namespace Krakenar.Core.Localization;

public interface ILanguageManager
{
  Task<Language> FindAsync(string idOrLocale, string propertyName, CancellationToken cancellationToken = default);
  Task SaveAsync(Language language, CancellationToken cancellationToken = default);
}

public class LanguageManager : ILanguageManager
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual ILanguageQuerier LanguageQuerier { get; }
  protected virtual ILanguageRepository LanguageRepository { get; }

  public LanguageManager(IApplicationContext applicationContext, ILanguageQuerier languageQuerier, ILanguageRepository languageRepository)
  {
    ApplicationContext = applicationContext;
    LanguageQuerier = languageQuerier;
    LanguageRepository = languageRepository;
  }

  public virtual async Task<Language> FindAsync(string idOrLocale, string propertyName, CancellationToken cancellationToken)
  {
    if (Guid.TryParse(idOrLocale, out Guid entityId))
    {
      LanguageId languageId = new(ApplicationContext.RealmId, entityId);
      Language? language = await LanguageRepository.LoadAsync(languageId, cancellationToken);
      if (language is not null)
      {
        return language;
      }
    }

    return await LanguageRepository.LoadAsync(idOrLocale, cancellationToken)
      ?? throw new EntityNotFoundException(ApplicationContext.RealmId, Language.EntityType, idOrLocale, propertyName);
  }

  public virtual async Task SaveAsync(Language language, CancellationToken cancellationToken)
  {
    if (language.Changes.Any(change => change is LanguageCreated || change is LanguageLocaleChanged))
    {
      LanguageId? conflictId = await LanguageQuerier.FindIdAsync(language.Locale, cancellationToken);
      if (conflictId is not null && !Equals(conflictId, language.Id))
      {
        throw new LocaleAlreadyUsedException(language, conflictId);
      }
    }

    await LanguageRepository.SaveAsync(language, cancellationToken);
  }
}
