namespace Krakenar.Core.Messages;

public interface IMessageRepository
{
  Task<Message?> LoadAsync(MessageId id, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<Message>> LoadAsync(IEnumerable<MessageId> ids, CancellationToken cancellationToken = default);

  Task SaveAsync(Message message, CancellationToken cancellationToken = default);
  Task SaveAsync(IEnumerable<Message> messages, CancellationToken cancellationToken = default);
}
