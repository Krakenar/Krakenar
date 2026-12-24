using Krakenar.Contracts;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Search;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Fields.Commands;
using Krakenar.Core.Fields.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Fields;

public class FieldTypeService : IFieldTypeService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<IFieldTypeService, FieldTypeService>();
    services.AddTransient<IFieldManager, FieldManager>();
    services.AddTransient<ICommandHandler<CreateOrReplaceFieldTypeCommand, CreateOrReplaceFieldTypeResult>, CreateOrReplaceFieldTypeCommandHandler>();
    services.AddTransient<ICommandHandler<DeleteFieldTypeCommand, FieldTypeDto>, DeleteFieldTypeCommandHandler>();
    services.AddTransient<ICommandHandler<UpdateFieldTypeCommand, FieldTypeDto>, UpdateFieldTypeCommandHandler>();
    services.AddTransient<IQueryHandler<ReadFieldTypeQuery, FieldTypeDto?>, ReadFieldTypeQueryHandler>();
    services.AddTransient<IQueryHandler<SearchFieldTypesQuery, SearchResults<FieldTypeDto>>, SearchFieldTypesQueryHandler>();
  }

  protected virtual ICommandBus CommandBus { get; }
  protected virtual IQueryBus QueryBus { get; }

  public FieldTypeService(ICommandBus commandBus, IQueryBus queryBus)
  {
    CommandBus = commandBus;
    QueryBus = queryBus;
  }

  public virtual async Task<CreateOrReplaceFieldTypeResult> CreateOrReplaceAsync(CreateOrReplaceFieldTypePayload payload, Guid? id, IRequestOptions? options)
  {
    CreateOrReplaceFieldTypeCommand command = new(payload, id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<FieldTypeDto> DeleteAsync(Guid id, IRequestOptions? options)
  {
    DeleteFieldTypeCommand command = new(id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<FieldTypeDto?> ReadAsync(Guid? id, string? uniqueName, IRequestOptions? options)
  {
    ReadFieldTypeQuery query = new(id, uniqueName);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<SearchResults<FieldTypeDto>> SearchAsync(SearchFieldTypesPayload payload, IRequestOptions? options)
  {
    SearchFieldTypesQuery query = new(payload);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<FieldTypeDto> UpdateAsync(Guid id, UpdateFieldTypePayload payload, IRequestOptions? options)
  {
    UpdateFieldTypeCommand command = new(id, payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }
}
