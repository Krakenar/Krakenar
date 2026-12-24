namespace Krakenar.Core.Contents;

public interface IContentRepository
{
  Task<Content?> LoadAsync(ContentId id, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<Content>> LoadAsync(IEnumerable<ContentId> ids, CancellationToken cancellationToken = default);

  Task SaveAsync(Content content, CancellationToken cancellationToken = default);
  Task SaveAsync(IEnumerable<Content> contents, CancellationToken cancellationToken = default);
}
