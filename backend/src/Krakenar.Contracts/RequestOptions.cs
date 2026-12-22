namespace Krakenar.Contracts;

public interface IRequestOptions
{
  CancellationToken CancellationToken { get; }

  string? ApiKey { get; }
  Credentials? Basic { get; }
  string? Bearer { get; }

  string? Realm { get; }
  string? Subject { get; }
}

public record RequestOptions : IRequestOptions
{
  public CancellationToken CancellationToken { get; set; }

  public string? ApiKey { get; set; }
  public Credentials? Basic { get; set; }
  public string? Bearer { get; set; }

  public string? Realm { get; set; }
  public string? Subject { get; set; }

  public RequestOptions(CancellationToken cancellationToken = default)
  {
    CancellationToken = cancellationToken;
  }
}
