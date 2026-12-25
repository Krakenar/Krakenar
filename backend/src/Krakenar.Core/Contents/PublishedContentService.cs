using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core.Contents.Queries;
using Krakenar.Core.Cqrs;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Contents;

public class PublishedContentService : IPublishedContentService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<IPublishedContentService, PublishedContentService>();
    services.AddTransient<IQueryHandler<ReadPublishedContentQuery, PublishedContentDto?>, ReadPublishedContentQueryHandler>();
    services.AddTransient<IQueryHandler<SearchPublishedContentsQuery, SearchResults<PublishedContentLocaleDto>>, SearchPublishedContentsQueryHandler>();
  }

  protected virtual IQueryBus QueryBus { get; }

  public PublishedContentService(IQueryBus queryBus)
  {
    QueryBus = queryBus;
  }

  public async Task<PublishedContentDto?> ReadAsync(Guid? id, PublishedContentKey? key, IRequestOptions? options)
  {
    ReadPublishedContentQuery query = new(id, key);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public async Task<SearchResults<PublishedContentLocaleDto>> SearchAsync(SearchPublishedContentsPayload payload, IRequestOptions? options)
  {
    SearchPublishedContentsQuery query = new(payload);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }
}
