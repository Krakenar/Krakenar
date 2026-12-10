using Krakenar.Core.Realms;
using System.Runtime.CompilerServices;

namespace Krakenar.Core;

public sealed class RealmMismatchException : Exception
{
  private RealmMismatchException(RealmId? expected, RealmId? actual, string? paramName)
  {
    Data["Expected"] = expected?.ToGuid();
    Data["Actual"] = actual?.ToGuid();
    Data["ParamName"] = paramName;
  }

  public static void ThrowIfMismatch(IEntityProvider2 expected, IEntityProvider2 actual, [CallerArgumentExpression(nameof(actual))] string? paramName = null)
  {
    RealmId? expectedRealm = expected.GetEntityKey().RealmId;
    RealmId? actualRealm = actual.GetEntityKey().RealmId;
    if (!Equals(expectedRealm, actualRealm))
    {
      throw new RealmMismatchException(expectedRealm, actualRealm, paramName);
    }
  }
}
