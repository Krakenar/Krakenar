using Krakenar.Contracts.Sessions;
using Logitar.CQRS;

namespace Krakenar.Core.Sessions.Queries;

public record ReadSessionQuery(Guid Id) : IQuery<SessionDto?>;

public class ReadSessionQueryHandler : IQueryHandler<ReadSessionQuery, SessionDto?>
{
  protected virtual ISessionQuerier SessionQuerier { get; }

  public ReadSessionQueryHandler(ISessionQuerier sessionQuerier)
  {
    SessionQuerier = sessionQuerier;
  }

  public virtual async Task<SessionDto?> HandleAsync(ReadSessionQuery query, CancellationToken cancellationToken)
  {
    return await SessionQuerier.ReadAsync(query.Id, cancellationToken);
  }
}
