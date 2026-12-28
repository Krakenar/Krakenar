using FluentValidation;
using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Senders.Settings;
using Krakenar.Core.Senders.Validators;

namespace Krakenar.Core.Senders.Settings;

public sealed record SendGridSettings : SenderSettings, ISendGridSettings
{
  [JsonIgnore]
  public override SenderProvider Provider { get; } = SenderProvider.SendGrid;

  public string ApiKey { get; }

  public SendGridSettings(string apiKey)
  {
    ApiKey = apiKey.Trim();
    new SendGridSettingsValidator(encrypted: true).ValidateAndThrow(this);
  }
}
