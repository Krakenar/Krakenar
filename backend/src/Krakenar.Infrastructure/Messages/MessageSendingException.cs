namespace Krakenar.Infrastructure.Messages;

public sealed class MessageSendingException : Exception
{
  public IReadOnlyDictionary<string, string>? ProviderData
  {
    get => (IReadOnlyDictionary<string, string>?)Data["ProviderData"];
    private set => Data["ProviderData"] = value;
  }

  public MessageSendingException(IReadOnlyDictionary<string, string>? data = null)
    : base("An error occurred while sending the message.")
  {
    ProviderData = data;
  }
}
