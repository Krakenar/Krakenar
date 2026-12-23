using Krakenar.Contracts.Contents;
using Krakenar.Core.Contents.Queries;
using Logitar.CQRS;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Contents;

public class PublishedContentService : IPublishedContentService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<IPublishedContentService, PublishedContentService>();
    services.AddTransient<IQueryHandler<ReadPublishedContentQuery, PublishedContentDto?>, ReadPublishedContentQueryHandler>();
  }

  protected virtual IQueryBus QueryBus { get; }

  public PublishedContentService(IQueryBus queryBus)
  {
    QueryBus = queryBus;
  }

  public async Task<PublishedContentDto?> ReadAsync(Guid? id, PublishedContentKey? key, CancellationToken cancellationToken)
  {
    ReadPublishedContentQuery query = new(id, key);
    return await QueryBus.ExecuteAsync(query, cancellationToken);
  }
}
