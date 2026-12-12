namespace Krakenar.Contracts.Senders.Settings;

public interface ITwilioSettings
{
  string AccountSid { get; }
  string AuthenticationToken { get; }
}

public record TwilioSettingsDto : ITwilioSettings
{
  public string AccountSid { get; set; } = string.Empty;
  public string AuthenticationToken { get; set; } = string.Empty;

  public TwilioSettingsDto()
  {
  }

  public TwilioSettingsDto(ITwilioSettings twilio) : this(twilio.AccountSid, twilio.AuthenticationToken)
  {
  }

  public TwilioSettingsDto(string accountSid, string authenticationToken)
  {
    AccountSid = accountSid;
    AuthenticationToken = authenticationToken;
  }
}
