namespace Krakenar.Contracts;

public interface IRequestOptions
{
  CancellationToken CancellationToken { get; }
}

public record RequestOptions : IRequestOptions
{
  public CancellationToken CancellationToken { get; set; }

  public RequestOptions(CancellationToken cancellationToken = default)
  {
    CancellationToken = cancellationToken;
  }
}
