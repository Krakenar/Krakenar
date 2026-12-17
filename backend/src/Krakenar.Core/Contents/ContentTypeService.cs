using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core.Contents.Commands;
using Krakenar.Core.Contents.Queries;
using Logitar.CQRS;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Contents;

public class ContentTypeService : IContentTypeService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<IContentTypeService, ContentTypeService>();
    services.AddTransient<IContentTypeManager, ContentTypeManager>();
    services.AddTransient<ICommandHandler<CreateOrReplaceContentTypeCommand, CreateOrReplaceContentTypeResult>, CreateOrReplaceContentTypeCommandHandler>();
    services.AddTransient<ICommandHandler<DeleteContentTypeCommand, ContentTypeDto>, DeleteContentTypeCommandHandler>();
    services.AddTransient<ICommandHandler<UpdateContentTypeCommand, ContentTypeDto>, UpdateContentTypeCommandHandler>();
    services.AddTransient<IQueryHandler<ReadContentTypeQuery, ContentTypeDto?>, ReadContentTypeQueryHandler>();
    services.AddTransient<IQueryHandler<SearchContentTypesQuery, SearchResults<ContentTypeDto>>, SearchContentTypesQueryHandler>();
  }

  protected virtual ICommandBus CommandBus { get; }
  protected virtual IQueryBus QueryBus { get; }

  public ContentTypeService(ICommandBus commandBus, IQueryBus queryBus)
  {
    CommandBus = commandBus;
    QueryBus = queryBus;
  }

  public virtual async Task<CreateOrReplaceContentTypeResult> CreateOrReplaceAsync(CreateOrReplaceContentTypePayload payload, Guid? id, IRequestOptions? options)
  {
    CreateOrReplaceContentTypeCommand command = new(payload, id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<ContentTypeDto> DeleteAsync(Guid id, IRequestOptions? options)
  {
    DeleteContentTypeCommand command = new(id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<ContentTypeDto?> ReadAsync(Guid? id, string? uniqueName, IRequestOptions? options)
  {
    ReadContentTypeQuery query = new(id, uniqueName);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<SearchResults<ContentTypeDto>> SearchAsync(SearchContentTypesPayload payload, IRequestOptions? options)
  {
    SearchContentTypesQuery query = new(payload);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<ContentTypeDto> UpdateAsync(Guid id, UpdateContentTypePayload payload, IRequestOptions? options)
  {
    UpdateContentTypeCommand command = new(id, payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }
}
