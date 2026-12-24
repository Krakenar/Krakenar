using Krakenar.Contracts.Sessions;
using Krakenar.Core.Cqrs;

namespace Krakenar.Core.Sessions.Queries;

public sealed record ReadSessionQuery(Guid Id) : IQuery<SessionDto?>;

internal sealed class ReadSessionQueryHandler : IQueryHandler<ReadSessionQuery, SessionDto?>
{
  private readonly ISessionQuerier _sessionQuerier;

  public ReadSessionQueryHandler(ISessionQuerier sessionQuerier)
  {
    _sessionQuerier = sessionQuerier;
  }

  public async Task<SessionDto?> HandleAsync(ReadSessionQuery query, CancellationToken cancellationToken)
  {
    return await _sessionQuerier.ReadAsync(query.Id, cancellationToken);
  }
}
