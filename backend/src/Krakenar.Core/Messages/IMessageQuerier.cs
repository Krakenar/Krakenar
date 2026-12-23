using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Search;

namespace Krakenar.Core.Messages;

public interface IMessageQuerier
{
  Task<IReadOnlyCollection<MessageId>> FindDuePendingIdsAsync(int limit, CancellationToken cancellationToken = default);

  Task<MessageDto> ReadAsync(Message id, CancellationToken cancellationToken = default);
  Task<MessageDto?> ReadAsync(MessageId id, CancellationToken cancellationToken = default);
  Task<MessageDto?> ReadAsync(Guid id, CancellationToken cancellationToken = default);

  Task<SearchResults<MessageDto>> SearchAsync(SearchMessagesPayload payload, CancellationToken cancellationToken = default);
}
