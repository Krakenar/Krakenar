using FluentValidation;
using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Senders.Settings;
using Krakenar.Core.Senders.Validators;

namespace Krakenar.Core.Senders.Settings;

public sealed record MailgunSettings : SenderSettings, IMailgunSettings
{
  [JsonIgnore]
  public override SenderProvider Provider { get; } = SenderProvider.Mailgun;

  public string ApiKey { get; }
  public string DomainName { get; }

  public MailgunSettings(string apiKey, string domainName)
  {
    ApiKey = apiKey.Trim();
    DomainName = domainName.Trim();
    new MailgunSettingsValidator(encrypted: true).ValidateAndThrow(this);
  }
}
