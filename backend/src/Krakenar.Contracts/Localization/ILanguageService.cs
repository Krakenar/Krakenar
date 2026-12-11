using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Localization;

public interface ILanguageService
{
  Task<CreateOrReplaceLanguageResult> CreateOrReplaceAsync(CreateOrReplaceLanguagePayload payload, Guid? id = null, IRequestOptions? options = null);
  Task<LanguageDto> DeleteAsync(Guid id, IRequestOptions? options = null);
  Task<LanguageDto?> ReadAsync(Guid? id = null, string? locale = null, bool isDefault = false, IRequestOptions? options = null);
  Task<SearchResults<LanguageDto>> SearchAsync(SearchLanguagesPayload payload, IRequestOptions? options = null);
  Task<LanguageDto> SetDefaultAsync(Guid id, IRequestOptions? options = null);
  Task<LanguageDto> UpdateTranslationsAsync(Guid id, UpdateLanguageTranslationsPayload payload, IRequestOptions? options = null);
}
