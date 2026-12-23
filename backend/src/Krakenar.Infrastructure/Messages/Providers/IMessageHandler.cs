using Krakenar.Core.Messages;

namespace Krakenar.Infrastructure.Messages.Providers;

public interface IMessageHandler
{
  Task<IReadOnlyDictionary<string, string>> HandleAsync(Message message, CancellationToken cancellationToken = default);
}
