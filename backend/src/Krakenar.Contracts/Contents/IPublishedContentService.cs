namespace Krakenar.Contracts.Contents;

public interface IPublishedContentService
{
  Task<PublishedContentDto?> ReadAsync(Guid? id = null, PublishedContentKey? key = null, CancellationToken cancellationToken = default);
}
