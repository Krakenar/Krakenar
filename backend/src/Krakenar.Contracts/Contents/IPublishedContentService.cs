namespace Krakenar.Contracts.Contents;

public interface IPublishedContentService
{
  Task<PublishedContentDto?> ReadAsync(Guid id, CancellationToken cancellationToken = default);
}
