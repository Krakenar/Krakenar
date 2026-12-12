using Krakenar.Contracts.Senders;

namespace Krakenar.Core.Senders;

public sealed class SenderProviderNotSupportedException : NotSupportedException
{
  public SenderProviderNotSupportedException(SenderProvider attemptedProvider)
    : base("The specified sender provider is not supported.")
  {
    Data["AttemptedProvider"] = attemptedProvider;
  }
}
