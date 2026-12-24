namespace Krakenar.Core.Cqrs;

public interface IQueryBus
{
  Task<TResult> ExecuteAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken = default);
}
