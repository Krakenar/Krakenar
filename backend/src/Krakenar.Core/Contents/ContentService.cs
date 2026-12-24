using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core.Contents.Commands;
using Krakenar.Core.Contents.Queries;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Fields.Validators;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Contents;

public class ContentService : IContentService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<IContentService, ContentService>();
    services.AddTransient<IContentManager, ContentManager>();
    services.AddTransient<IFieldValueValidatorFactory, FieldValueValidatorFactory>();
    services.AddTransient<ICommandHandler<CreateOrReplaceContentCommand, CreateOrReplaceContentResult>, CreateOrReplaceContentCommandHandler>();
    services.AddTransient<ICommandHandler<DeleteContentCommand, ContentDto>, DeleteContentCommandHandler>();
    services.AddTransient<ICommandHandler<PublishContentCommand, ContentDto>, PublishContentCommandHandler>();
    services.AddTransient<ICommandHandler<SaveContentLocaleCommand, ContentDto>, SaveContentLocaleCommandHandler>();
    services.AddTransient<ICommandHandler<UnpublishContentCommand, ContentDto>, UnpublishContentCommandHandler>();
    services.AddTransient<IQueryHandler<ReadContentQuery, ContentDto?>, ReadContentQueryHandler>();
    services.AddTransient<IQueryHandler<SearchContentLocalesQuery, SearchResults<ContentLocaleDto>>, SearchContentLocalesQueryHandler>();
  }

  protected virtual ICommandBus CommandBus { get; }
  protected virtual IQueryBus QueryBus { get; }

  public ContentService(ICommandBus commandBus, IQueryBus queryBus)
  {
    CommandBus = commandBus;
    QueryBus = queryBus;
  }

  public virtual async Task<CreateOrReplaceContentResult> CreateOrReplaceAsync(CreateOrReplaceContentPayload payload, Guid? id, IRequestOptions? options)
  {
    CreateOrReplaceContentCommand command = new(payload, id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<ContentDto> DeleteAsync(Guid id, string? language, IRequestOptions? options)
  {
    DeleteContentCommand command = new(id, language);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<ContentDto> PublishAsync(Guid id, string? language, IRequestOptions? options)
  {
    PublishContentCommand command = new(id, language);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<ContentDto?> ReadAsync(Guid id, IRequestOptions? options)
  {
    ReadContentQuery query = new(id);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<ContentDto> SaveLocaleAsync(Guid id, string language, SaveContentLocalePayload payload, IRequestOptions? options)
  {
    SaveContentLocaleCommand command = new(id, language, payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<SearchResults<ContentLocaleDto>> SearchLocalesAsync(SearchContentLocalesPayload payload, IRequestOptions? options)
  {
    SearchContentLocalesQuery query = new(payload);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<ContentDto> UnpublishAsync(Guid id, string? language, IRequestOptions? options)
  {
    UnpublishContentCommand command = new(id, language);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }
}
