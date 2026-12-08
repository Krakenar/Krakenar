namespace Krakenar.Core;

public sealed class RealmMismatchException : Exception
{
  public RealmMismatchException(int? expectedId, int? attemptedId, string paramName)
    : base("The realm was not expected.")
  {
    Data["ExpectedId"] = expectedId;
    Data["AttemptedId"] = attemptedId;
    Data["ParamName"] = paramName;
  }
}
