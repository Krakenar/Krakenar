using Logitar;

namespace Krakenar.Core;

public class TooManyResultsException : Exception
{
  public TooManyResultsException(Type type, int expectedCount, int actualCount)
    : base("There are too many results.")
  {
    Data["TypeName"] = type.GetNamespaceQualifiedName();
    Data["ExpectedCount"] = expectedCount;
    Data["ActualCount"] = actualCount;
  }
}

public class TooManyResultsException<T> : TooManyResultsException
{
  public TooManyResultsException(int expectedCount, int actualCount)
    : base(typeof(T), expectedCount, actualCount)
  {
  }

  public static TooManyResultsException<T> ExpectedSingle(int actualCount) => new(expectedCount: 1, actualCount);
}
