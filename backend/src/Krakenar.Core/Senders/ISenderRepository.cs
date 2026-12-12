using Krakenar.Contracts.Senders;

namespace Krakenar.Core.Senders;

public interface ISenderRepository
{
  Task<Sender?> LoadAsync(SenderId id, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<Sender>> LoadAsync(IEnumerable<SenderId> ids, CancellationToken cancellationToken = default);
  Task<Sender?> LoadDefaultAsync(SenderKind kind, CancellationToken cancellationToken = default);

  Task SaveAsync(Sender sender, CancellationToken cancellationToken = default);
  Task SaveAsync(IEnumerable<Sender> senders, CancellationToken cancellationToken = default);
}
