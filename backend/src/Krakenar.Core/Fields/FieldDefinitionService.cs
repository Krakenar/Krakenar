using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Fields;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Fields.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Fields;

public class FieldDefinitionService : IFieldDefinitionService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<IFieldDefinitionService, FieldDefinitionService>();
    services.AddTransient<ICommandHandler<CreateOrReplaceFieldDefinitionCommand, ContentTypeDto>, CreateOrReplaceFieldDefinitionCommandHandler>();
    services.AddTransient<ICommandHandler<DeleteFieldDefinitionCommand, ContentTypeDto>, DeleteFieldDefinitionCommandHandler>();
    services.AddTransient<ICommandHandler<SwapFieldDefinitionsCommand, ContentTypeDto>, SwapFieldDefinitionsCommandHandler>();
    services.AddTransient<ICommandHandler<UpdateFieldDefinitionCommand, ContentTypeDto>, UpdateFieldDefinitionCommandHandler>();
  }

  protected virtual ICommandBus CommandBus { get; }

  public FieldDefinitionService(ICommandBus commandBus)
  {
    CommandBus = commandBus;
  }

  public virtual async Task<ContentTypeDto> CreateOrReplaceAsync(
    Guid contentTypeId,
    CreateOrReplaceFieldDefinitionPayload payload,
    Guid? fieldId,
    IRequestOptions? options)
  {
    CreateOrReplaceFieldDefinitionCommand command = new(contentTypeId, payload, fieldId);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<ContentTypeDto> DeleteAsync(Guid contentTypeId, Guid fieldId, IRequestOptions? options)
  {
    DeleteFieldDefinitionCommand command = new(contentTypeId, fieldId);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<ContentTypeDto> SwapAsync(Guid contentTypeId, SwapFieldDefinitionsPayload payload, IRequestOptions? options)
  {
    SwapFieldDefinitionsCommand command = new(contentTypeId, payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<ContentTypeDto> UpdateAsync(
    Guid contentTypeId,
    Guid fieldId,
    UpdateFieldDefinitionPayload payload,
    IRequestOptions? options)
  {
    UpdateFieldDefinitionCommand command = new(contentTypeId, fieldId, payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }
}
