using FluentValidation;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Search;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Localization.Validators;

namespace Krakenar.Core.Localization.Queries;

public sealed record SearchLanguagesQuery(SearchLanguagesPayload Payload) : IQuery<SearchResults<LanguageDto>>;

internal sealed class SearchLanguagesQueryHandler : IQueryHandler<SearchLanguagesQuery, SearchResults<LanguageDto>>
{
  private readonly ILanguageQuerier _languageQuerier;

  public SearchLanguagesQueryHandler(ILanguageQuerier languageQuerier)
  {
    _languageQuerier = languageQuerier;
  }

  public async Task<SearchResults<LanguageDto>> HandleAsync(SearchLanguagesQuery query, CancellationToken cancellationToken)
  {
    SearchLanguagesPayload payload = query.Payload;
    new SearchLanguagesValidator().ValidateAndThrow(payload);

    return await _languageQuerier.SearchAsync(payload, cancellationToken);
  }
}
