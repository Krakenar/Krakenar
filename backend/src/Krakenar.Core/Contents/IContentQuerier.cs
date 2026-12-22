using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core.Fields;
using Krakenar.Core.Localization;

namespace Krakenar.Core.Contents;

public interface IContentQuerier
{
  Task<IReadOnlyCollection<FieldValueConflict>> FindConflictsAsync(
    ContentTypeId contentTypeId,
    ContentId contentId,
    LanguageId? languageId,
    ContentStatus status,
    IReadOnlyDictionary<Guid, FieldValue> fieldValues,
    CancellationToken cancellationToken = default);
  Task<IReadOnlyDictionary<Guid, Guid>> FindContentTypeIdsAsync(IEnumerable<Guid> contentIds, CancellationToken cancellationToken = default);
  Task<ContentId?> FindIdAsync(ContentTypeId contentTypeId, LanguageId? languageId, UniqueName uniqueName, CancellationToken cancellationToken = default);
  Task<ContentId?> FindPublishedIdAsync(ContentTypeId contentTypeId, LanguageId? languageId, UniqueName uniqueName, CancellationToken cancellationToken = default);

  Task<ContentDto> ReadAsync(Content content, CancellationToken cancellationToken = default);
  Task<ContentDto?> ReadAsync(ContentId contentId, CancellationToken cancellationToken = default);
  Task<ContentDto?> ReadAsync(Guid id, CancellationToken cancellationToken = default);

  Task<SearchResults<ContentLocaleDto>> SearchLocalesAsync(SearchContentLocalesPayload payload, CancellationToken cancellationToken = default);
}
