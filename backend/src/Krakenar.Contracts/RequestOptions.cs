namespace Krakenar.Contracts;

public interface IRequestOptions
{
  CancellationToken CancellationToken { get; }
}

public class RequestOptions : IRequestOptions
{
  public CancellationToken CancellationToken { get; set; }

  public RequestOptions(CancellationToken cancellationToken = default)
  {
    CancellationToken = cancellationToken;
  }
}
