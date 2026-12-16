using Krakenar.Contracts.Messages;

namespace Krakenar.Core.Messages;

public sealed class MissingToRecipientException : DomainException
{
  public MissingToRecipientException(string propertyName)
    : base($"The message must have at least one {RecipientType.To} recipient.")
  {
    Data["PropertyName"] = propertyName;
  }
}
