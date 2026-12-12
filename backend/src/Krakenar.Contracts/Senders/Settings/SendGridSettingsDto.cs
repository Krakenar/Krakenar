namespace Krakenar.Contracts.Senders.Settings;

public interface ISendGridSettings
{
  string ApiKey { get; }
}

public record SendGridSettingsDto : ISendGridSettings
{
  public string ApiKey { get; set; } = string.Empty;

  public SendGridSettingsDto()
  {
  }

  public SendGridSettingsDto(ISendGridSettings sendGrid) : this(sendGrid.ApiKey)
  {
  }

  public SendGridSettingsDto(string apiKey)
  {
    ApiKey = apiKey;
  }
}
