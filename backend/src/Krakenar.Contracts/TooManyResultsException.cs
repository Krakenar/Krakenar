using Logitar;

namespace Krakenar.Contracts;

public abstract class TooManyResultsException : Exception
{
  protected TooManyResultsException(Type type, int expectedCount, int actualCount)
    : base("There are too many results.")
  {
    Data["TypeName"] = type.GetNamespaceQualifiedName();
    Data["ExpectedCount"] = expectedCount;
    Data["ActualCount"] = actualCount;
  }
}

public sealed class TooManyResultsException<T> : TooManyResultsException
{
  public TooManyResultsException(int expectedCount, int actualCount)
    : base(typeof(T), expectedCount, actualCount)
  {
  }

  public static TooManyResultsException<T> ExpectedSingle(int actualCount) => new(expectedCount: 1, actualCount);
}
