using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Messages;

public interface IMessageService
{
  Task<MessageDto> CancelAsync(Guid id, IRequestOptions? options = null);
  Task<MessageDto?> ReadAsync(Guid id, IRequestOptions? options = null);
  Task<SearchResults<MessageDto>> SearchAsync(SearchMessagesPayload payload, IRequestOptions? options = null);
  Task<SendMessageResult> SendAsync(SendMessagePayload payload, IRequestOptions? options = null);
}
