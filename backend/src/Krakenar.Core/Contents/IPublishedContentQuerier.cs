using Krakenar.Contracts.Contents;

namespace Krakenar.Core.Contents;

public interface IPublishedContentQuerier
{
  Task<PublishedContentDto?> ReadAsync(Guid id, CancellationToken cancellationToken = default);
}
