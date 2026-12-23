using Krakenar.Client.Search;
using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Senders;

namespace Krakenar.Client.Senders;

internal sealed class SenderClient : KrakenarClient, ISenderService
{
  private const string BasePath = "/api/senders";

  public SenderClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public async Task<CreateOrReplaceSenderResult> CreateOrReplaceAsync(CreateOrReplaceSenderPayload payload, Guid? id, IRequestOptions? options)
  {
    ApiResult<SenderDto> result = id.HasValue
      ? await PutAsync<SenderDto>(GetPath(id), payload, options)
      : await PostAsync<SenderDto>(GetPath(), payload, options);
    return new CreateOrReplaceSenderResult(result.GetValue(), result.StatusCode == HttpStatusCode.Created);
  }

  public async Task<SenderDto> DeleteAsync(Guid id, IRequestOptions? options)
  {
    return (await DeleteAsync<SenderDto>(GetPath(id), options)).GetValue();
  }

  public async Task<SenderDto?> ReadAsync(Guid? id, SenderKind? kind, IRequestOptions? options)
  {
    Dictionary<Guid, SenderDto> senders = new(capacity: 2);

    if (id.HasValue)
    {
      SenderDto? sender = (await GetAsync<SenderDto>(GetPath(id), options)).Value;
      if (sender is not null)
      {
        senders[sender.Id] = sender;
      }
    }

    if (kind.HasValue)
    {
      SenderDto? sender = (await GetAsync<SenderDto>(new Uri($"{BasePath}/default/{kind}", UriKind.Relative), options)).Value;
      if (sender is not null)
      {
        senders[sender.Id] = sender;
      }
    }

    if (senders.Count > 1)
    {
      throw TooManyResultsException<SenderDto>.ExpectedSingle(senders.Count);
    }

    return senders.Values.SingleOrDefault();
  }

  public async Task<SearchResults<SenderDto>> SearchAsync(SearchSendersPayload payload, IRequestOptions? options)
  {
    Dictionary<string, List<object?>> parameters = payload.ToQueryParameters();
    if (payload.Kind.HasValue)
    {
      parameters["kind"] = [payload.Kind.Value];
    }
    if (payload.Provider.HasValue)
    {
      parameters["provider"] = [payload.Provider.Value];
    }
    return (await GetAsync<SearchResults<SenderDto>>(new Uri($"{BasePath}?{parameters.ToQueryString()}", UriKind.Relative), options)).GetValue();
  }

  public async Task<SenderDto> SetDefaultAsync(Guid id, IRequestOptions? options)
  {
    return (await PutAsync<SenderDto>(new Uri($"{GetPath(id)}/default", UriKind.Relative), payload: null, options)).GetValue();
  }

  public async Task<SenderDto> UpdateAsync(Guid id, UpdateSenderPayload payload, IRequestOptions? options)
  {
    return (await PatchAsync<SenderDto>(GetPath(id), payload, options)).GetValue();
  }

  private static Uri GetPath(Guid? id = null) => new(id.HasValue ? $"{BasePath}/{id}" : BasePath, UriKind.Relative);
}
