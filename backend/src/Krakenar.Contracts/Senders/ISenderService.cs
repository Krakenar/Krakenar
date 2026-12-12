using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Senders;

public interface ISenderService
{
  Task<CreateOrReplaceSenderResult> CreateOrReplaceAsync(CreateOrReplaceSenderPayload payload, Guid? id = null, IRequestOptions? options = null);
  Task<SenderDto> DeleteAsync(Guid id, IRequestOptions? options = null);
  Task<SenderDto?> ReadAsync(Guid? id = null, SenderKind? kind = null, IRequestOptions? options = null);
  Task<SearchResults<SenderDto>> SearchAsync(SearchSendersPayload payload, IRequestOptions? options = null);
  Task<SenderDto> SetDefaultAsync(Guid id, IRequestOptions? options = null);
  Task<SenderDto> UpdateAsync(Guid id, UpdateSenderPayload payload, IRequestOptions? options = null);
}
