using Krakenar.Contracts.Passwords;
using Krakenar.Core.Cqrs;

namespace Krakenar.Core.Passwords.Queries;

public sealed record ReadOneTimePasswordQuery(Guid Id) : IQuery<OneTimePasswordDto?>;

internal sealed class ReadOneTimePasswordQueryHandler : IQueryHandler<ReadOneTimePasswordQuery, OneTimePasswordDto?>
{
  private readonly IOneTimePasswordQuerier _oneTimePasswordQuerier;

  public ReadOneTimePasswordQueryHandler(IOneTimePasswordQuerier oneTimePasswordQuerier)
  {
    _oneTimePasswordQuerier = oneTimePasswordQuerier;
  }

  public async Task<OneTimePasswordDto?> HandleAsync(ReadOneTimePasswordQuery query, CancellationToken cancellationToken)
  {
    return await _oneTimePasswordQuerier.ReadAsync(query.Id, cancellationToken);
  }
}
