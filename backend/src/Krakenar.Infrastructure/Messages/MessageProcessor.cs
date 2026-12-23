using Krakenar.Contracts.Messages;
using Krakenar.Core;
using Krakenar.Core.Messages;
using Krakenar.Core.Senders;
using Krakenar.Infrastructure.Messages.Providers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Krakenar.Infrastructure.Messages;

public interface IMessageProcessor
{
  Task ProcessAsync(MessageId messageId, CancellationToken cancellationToken = default);
}

internal sealed class MessageProcessor : IMessageProcessor
{
  private readonly ILogger<MessageProcessor> _logger;
  private readonly IMessageRepository _messageRepository;
  private readonly ISenderRepository _senderRepository;
  private readonly IServiceProvider _serviceProvider;

  public MessageProcessor(
    ILogger<MessageProcessor> logger,
    IMessageRepository messageRepository,
    ISenderRepository senderRepository,
    IServiceProvider serviceProvider)
  {
    _logger = logger;
    _messageRepository = messageRepository;
    _senderRepository = senderRepository;
    _serviceProvider = serviceProvider;
  }

  public async Task ProcessAsync(MessageId messageId, CancellationToken cancellationToken)
  {
    Message? message = await _messageRepository.LoadAsync(messageId, cancellationToken);
    if (message is null || message.IsDeleted || message.Status != MessageStatus.Pending)
    {
      return;
    }

    message.Process();
    await _messageRepository.SaveAsync(message, cancellationToken);

    IReadOnlyDictionary<string, string> data = new Dictionary<string, string>().AsReadOnly();
    bool succeeded = false;
    try
    {
      Sender? sender = await _senderRepository.LoadAsync(message.Sender.Id, cancellationToken);
      if (sender is null || sender.IsDeleted)
      {
        throw new EntityNotFoundException(message.Sender.Id, "SenderId");
      }

      IProviderStrategy strategy = _serviceProvider.GetRequiredKeyedService<IProviderStrategy>(sender.Provider);

      IMessageHandler handler = strategy.GetHandler(sender.Settings);
      if (!message.IsDryRun)
      {
        data = await handler.HandleAsync(message, cancellationToken);
      }
      succeeded = true;
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
      throw;
    }
    catch (MessageSendingException exception)
    {
      if (exception.ProviderData is not null)
      {
        data = exception.ProviderData;
      }
    }
    catch (Exception exception)
    {
      _logger.LogError(exception, "An exception occurred while processing message 'Id={MessageId}'.", message.Id);
    }

    if (succeeded)
    {
      message.Succeed(data);
    }
    else
    {
      message.Fail(data);
    }

    await _messageRepository.SaveAsync(message, cancellationToken);
  }
}
