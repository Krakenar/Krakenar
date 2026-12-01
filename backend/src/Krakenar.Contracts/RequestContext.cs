namespace Krakenar.Contracts;

public class RequestContext : IRequestContext
{
  public CancellationToken CancellationToken { get; set; }

  public RequestContext(CancellationToken cancellationToken = default)
  {
    CancellationToken = cancellationToken;
  }
}
