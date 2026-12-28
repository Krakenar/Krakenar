using FluentValidation;
using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Senders.Settings;
using Krakenar.Core.Senders.Validators;

namespace Krakenar.Core.Senders.Settings;

public sealed record TwilioSettings : SenderSettings, ITwilioSettings
{
  [JsonIgnore]
  public override SenderProvider Provider { get; } = SenderProvider.Twilio;

  public string AccountSid { get; }
  public string AuthenticationToken { get; }

  public TwilioSettings(string accountSid, string authenticationToken)
  {
    AccountSid = accountSid.Trim();
    AuthenticationToken = authenticationToken.Trim();
    new TwilioSettingsValidator(encrypted: true).ValidateAndThrow(this);
  }
}
