namespace Krakenar.Contracts;

public interface IRequestContext
{
  CancellationToken CancellationToken { get; }
}
