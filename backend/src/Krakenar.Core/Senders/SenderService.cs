using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Senders;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Senders.Commands;
using Krakenar.Core.Senders.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Senders;

public class SenderService : ISenderService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<ISenderService, SenderService>();
    services.AddTransient<ISenderManager, SenderManager>();
    services.AddTransient<ICommandHandler<CreateOrReplaceSenderCommand, CreateOrReplaceSenderResult>, CreateOrReplaceSenderCommandHandler>();
    services.AddTransient<ICommandHandler<DeleteSenderCommand, SenderDto>, DeleteSenderCommandHandler>();
    services.AddTransient<ICommandHandler<SetDefaultSenderCommand, SenderDto>, SetDefaultSenderCommandHandler>();
    services.AddTransient<ICommandHandler<UpdateSenderCommand, SenderDto>, UpdateSenderCommandHandler>();
    services.AddTransient<IQueryHandler<ReadSenderQuery, SenderDto?>, ReadSenderQueryHandler>();
    services.AddTransient<IQueryHandler<SearchSendersQuery, SearchResults<SenderDto>>, SearchSendersQueryHandler>();
  }

  protected virtual ICommandBus CommandBus { get; }
  protected virtual IQueryBus QueryBus { get; }

  public SenderService(ICommandBus commandBus, IQueryBus queryBus)
  {
    CommandBus = commandBus;
    QueryBus = queryBus;
  }

  public virtual async Task<CreateOrReplaceSenderResult> CreateOrReplaceAsync(CreateOrReplaceSenderPayload payload, Guid? id, IRequestOptions? options)
  {
    CreateOrReplaceSenderCommand command = new(payload, id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<SenderDto> DeleteAsync(Guid id, IRequestOptions? options)
  {
    DeleteSenderCommand command = new(id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<SenderDto?> ReadAsync(Guid? id, SenderKind? kind, IRequestOptions? options)
  {
    ReadSenderQuery query = new(id, kind);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<SearchResults<SenderDto>> SearchAsync(SearchSendersPayload payload, IRequestOptions? options)
  {
    SearchSendersQuery query = new(payload);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<SenderDto> SetDefaultAsync(Guid id, IRequestOptions? options)
  {
    SetDefaultSenderCommand command = new(id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<SenderDto> UpdateAsync(Guid id, UpdateSenderPayload payload, IRequestOptions? options)
  {
    UpdateSenderCommand command = new(id, payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }
}
