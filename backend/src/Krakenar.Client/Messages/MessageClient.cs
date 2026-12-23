using Krakenar.Client.Search;
using Krakenar.Contracts;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Search;

namespace Krakenar.Client.Messages;

internal sealed class MessageClient : KrakenarClient, IMessageService
{
  private const string BasePath = "/api/messages";

  public MessageClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public async Task<MessageDto> CancelAsync(Guid id, IRequestOptions? options)
  {
    return (await PostAsync<MessageDto>(new Uri($"{GetPath(id)}/cancel", UriKind.Relative), payload: null, options)).GetValue();
  }

  public async Task<MessageDto?> ReadAsync(Guid id, IRequestOptions? options)
  {
    return (await GetAsync<MessageDto>(GetPath(id), options)).Value;
  }

  public async Task<SearchResults<MessageDto>> SearchAsync(SearchMessagesPayload payload, IRequestOptions? options)
  {
    Dictionary<string, List<object?>> parameters = payload.ToQueryParameters();
    if (payload.SenderId.HasValue)
    {
      parameters["sender"] = [payload.SenderId.Value];
    }
    if (payload.TemplateId.HasValue)
    {
      parameters["template"] = [payload.TemplateId.Value];
    }
    if (payload.UserId.HasValue)
    {
      parameters["user"] = [payload.UserId.Value];
    }
    if (payload.IsDemo.HasValue)
    {
      parameters["demo"] = [payload.IsDemo.Value];
    }
    if (payload.Status.HasValue)
    {
      parameters["status"] = [payload.Status.Value];
    }
    return (await GetAsync<SearchResults<MessageDto>>(new Uri($"{BasePath}?{parameters.ToQueryString()}", UriKind.Relative), options)).GetValue();
  }

  public async Task<SendMessageResult> SendAsync(SendMessagePayload payload, IRequestOptions? options)
  {
    return (await PostAsync<SendMessageResult>(GetPath(), payload, options)).GetValue();
  }

  private static Uri GetPath(Guid? id = null) => new(id.HasValue ? $"{BasePath}/{id}" : BasePath, UriKind.Relative);
}
