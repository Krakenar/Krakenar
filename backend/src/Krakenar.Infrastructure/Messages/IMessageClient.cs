using Krakenar.Core.Messages;
using Krakenar.Core.Senders;

namespace Krakenar.Infrastructure.Messages;

public interface IMessageClient
{
  Task<IReadOnlyDictionary<string, string>> SendAsync(Message message, Sender sender, CancellationToken cancellationToken = default);
}
