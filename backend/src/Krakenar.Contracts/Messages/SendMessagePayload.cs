namespace Krakenar.Contracts.Messages;

public record SendMessagePayload
{
  public string Sender { get; set; } = string.Empty;
  public List<RecipientPayload> Recipients { get; set; } = [];

  public string Template { get; set; } = string.Empty;

  public bool IgnoreUserLocale { get; set; }
  public string? Locale { get; set; }

  public Dictionary<string, string> Variables { get; set; } = [];

  public bool IsDemo { get; set; }
  public bool IsDryRun { get; set; }

  public DateTime? ScheduledOn { get; set; }

  public SendMessagePayload()
  {
  }

  public SendMessagePayload(string sender, string template)
  {
    Sender = sender;
    Template = template;
  }
}
