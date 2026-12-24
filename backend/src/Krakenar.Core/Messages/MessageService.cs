using Krakenar.Contracts;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Search;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Messages.Commands;
using Krakenar.Core.Messages.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Messages;

public class MessageService : IMessageService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<IMessageService, MessageService>();
    services.AddTransient<ICommandHandler<CancelMessageCommand, MessageDto>, CancelMessageCommandHandler>();
    services.AddTransient<ICommandHandler<SendMessageCommand, SendMessageResult>, SendMessageCommandHandler>();
    services.AddTransient<IQueryHandler<ReadMessageQuery, MessageDto?>, ReadMessageQueryHandler>();
    services.AddTransient<IQueryHandler<SearchMessagesQuery, SearchResults<MessageDto>>, SearchMessagesQueryHandler>();
  }

  protected virtual ICommandBus CommandBus { get; }
  protected virtual IQueryBus QueryBus { get; }

  public MessageService(ICommandBus commandBus, IQueryBus queryBus)
  {
    CommandBus = commandBus;
    QueryBus = queryBus;
  }

  public virtual async Task<MessageDto> CancelAsync(Guid id, IRequestOptions? options)
  {
    CancelMessageCommand command = new(id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<MessageDto?> ReadAsync(Guid id, IRequestOptions? options)
  {
    ReadMessageQuery query = new(id);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<SearchResults<MessageDto>> SearchAsync(SearchMessagesPayload payload, IRequestOptions? options)
  {
    SearchMessagesQuery query = new(payload);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<SendMessageResult> SendAsync(SendMessagePayload payload, IRequestOptions? options)
  {
    SendMessageCommand command = new(payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }
}
