using Krakenar.Contracts;
using Krakenar.Contracts.Localization;
using Krakenar.Core.Cqrs;

namespace Krakenar.Core.Localization.Queries;

public sealed record ReadLanguageQuery(Guid? Id, string? Locale, bool IsDefault) : IQuery<LanguageDto?>;

internal sealed class ReadLanguageQueryHandler : IQueryHandler<ReadLanguageQuery, LanguageDto?>
{
  private readonly ILanguageQuerier _languageQuerier;

  public ReadLanguageQueryHandler(ILanguageQuerier languageQuerier)
  {
    _languageQuerier = languageQuerier;
  }

  public async Task<LanguageDto?> HandleAsync(ReadLanguageQuery query, CancellationToken cancellationToken)
  {
    Dictionary<Guid, LanguageDto> languages = new(capacity: 3);

    if (query.Id.HasValue)
    {
      LanguageDto? language = await _languageQuerier.ReadAsync(query.Id.Value, cancellationToken);
      if (language is not null)
      {
        languages[language.Id] = language;
      }
    }

    if (!string.IsNullOrWhiteSpace(query.Locale))
    {
      LanguageDto? language = await _languageQuerier.ReadAsync(query.Locale, cancellationToken);
      if (language is not null)
      {
        languages[language.Id] = language;
      }
    }

    if (query.IsDefault)
    {
      LanguageDto language = await _languageQuerier.ReadDefaultAsync(cancellationToken);
      languages[language.Id] = language;
    }

    if (languages.Count > 1)
    {
      throw TooManyResultsException<LanguageDto>.ExpectedSingle(languages.Count);
    }

    return languages.SingleOrDefault().Value;
  }
}
