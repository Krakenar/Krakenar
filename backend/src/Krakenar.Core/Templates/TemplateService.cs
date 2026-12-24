using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Templates;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Templates.Commands;
using Krakenar.Core.Templates.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Templates;

public class TemplateService : ITemplateService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<ITemplateService, TemplateService>();
    services.AddTransient<ITemplateManager, TemplateManager>();
    services.AddTransient<ICommandHandler<CreateOrReplaceTemplateCommand, CreateOrReplaceTemplateResult>, CreateOrReplaceTemplateCommandHandler>();
    services.AddTransient<ICommandHandler<DeleteTemplateCommand, TemplateDto>, DeleteTemplateCommandHandler>();
    services.AddTransient<ICommandHandler<UpdateTemplateCommand, TemplateDto>, UpdateTemplateCommandHandler>();
    services.AddTransient<IQueryHandler<ReadTemplateQuery, TemplateDto?>, ReadTemplateQueryHandler>();
    services.AddTransient<IQueryHandler<SearchTemplatesQuery, SearchResults<TemplateDto>>, SearchTemplatesQueryHandler>();
  }

  protected virtual ICommandBus CommandBus { get; }
  protected virtual IQueryBus QueryBus { get; }

  public TemplateService(ICommandBus commandBus, IQueryBus queryBus)
  {
    CommandBus = commandBus;
    QueryBus = queryBus;
  }

  public virtual async Task<CreateOrReplaceTemplateResult> CreateOrReplaceAsync(CreateOrReplaceTemplatePayload payload, Guid? id, IRequestOptions? options)
  {
    CreateOrReplaceTemplateCommand command = new(payload, id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<TemplateDto> DeleteAsync(Guid id, IRequestOptions? options)
  {
    DeleteTemplateCommand command = new(id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<TemplateDto?> ReadAsync(Guid? id, string? uniqueName, IRequestOptions? options)
  {
    ReadTemplateQuery query = new(id, uniqueName);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<SearchResults<TemplateDto>> SearchAsync(SearchTemplatesPayload payload, IRequestOptions? options)
  {
    SearchTemplatesQuery query = new(payload);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<TemplateDto> UpdateAsync(Guid id, UpdateTemplatePayload payload, IRequestOptions? options)
  {
    UpdateTemplateCommand command = new(id, payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }
}
