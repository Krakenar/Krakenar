using Krakenar.Core.Localization.Events;

namespace Krakenar.Core.Localization;

public interface ILanguageManager
{
  Task SaveAsync(Language language, CancellationToken cancellationToken = default);
}

public class LanguageManager : ILanguageManager
{
  protected virtual ILanguageQuerier LanguageQuerier { get; }
  protected virtual ILanguageRepository LanguageRepository { get; }

  public LanguageManager(ILanguageQuerier languageQuerier, ILanguageRepository languageRepository)
  {
    LanguageQuerier = languageQuerier;
    LanguageRepository = languageRepository;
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
