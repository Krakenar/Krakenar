namespace Krakenar.Core.Users.Events;

public sealed class UserPhoneChanged : HistoryEvent
{
  public Change<string> CountryCode { get; }
  public Change<string> Number { get; }
  public Change<string> Extension { get; }
  public Change<bool> IsVerified { get; }

  public UserPhoneChanged(Change<string> countryCode, Change<string> number, Change<string> extension, Change<bool> isVerified)
  {
    CountryCode = countryCode;
    Number = number;
    Extension = extension;
    IsVerified = isVerified;
  }
}
