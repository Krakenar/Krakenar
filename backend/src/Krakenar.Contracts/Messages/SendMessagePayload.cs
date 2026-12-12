namespace Krakenar.Contracts.Messages;

public record SendMessagePayload
{
  public string Sender { get; set; } = string.Empty;
  public string Template { get; set; } = string.Empty;

  public List<RecipientPayload> Recipients { get; set; } = [];

  public bool IgnoreUserLocale { get; set; }
  public string? Locale { get; set; }

  public List<VariableDto> Variables { get; set; } = [];

  public bool IsDemo { get; set; }

  public SendMessagePayload()
  {
  }

  public SendMessagePayload(string sender, string template)
  {
    Sender = sender;
    Template = template;
  }
}
