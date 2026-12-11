namespace Krakenar.Contracts.Senders.Settings;

public interface IMailgunSettings
{
  string ApiKey { get; }
  string DomainName { get; }
}

public record MailgunSettingsDto : IMailgunSettings
{
  public string ApiKey { get; set; } = string.Empty;
  public string DomainName { get; set; } = string.Empty;

  public MailgunSettingsDto()
  {
  }

  public MailgunSettingsDto(IMailgunSettings mailgun) : this(mailgun.ApiKey, mailgun.DomainName)
  {
  }

  public MailgunSettingsDto(string apiKey, string domainName)
  {
    ApiKey = apiKey;
    DomainName = domainName;
  }
}
