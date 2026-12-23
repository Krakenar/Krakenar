using Krakenar.Contracts.Messages;

namespace Krakenar.Core.Messages;

public sealed class RecipientTypeNotSupportedException : NotSupportedException
{
  public RecipientTypeNotSupportedException(RecipientType recipientType)
    : base($"The recipient type '{recipientType}' is not supported.")
  {
    Data["RecipientType"] = recipientType;
  }
}
