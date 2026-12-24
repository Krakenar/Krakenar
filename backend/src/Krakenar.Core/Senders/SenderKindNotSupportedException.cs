using Krakenar.Contracts.Senders;

namespace Krakenar.Core.Senders;

public sealed class SenderKindNotSupportedException : NotSupportedException
{
  public SenderKindNotSupportedException(SenderKind attemptedKind)
    : base("The specified sender kind is not supported.")
  {
    Data["AttemptedKind"] = attemptedKind;
  }
}
