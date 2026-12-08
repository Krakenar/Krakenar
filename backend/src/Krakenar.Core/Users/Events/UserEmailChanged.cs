namespace Krakenar.Core.Users.Events;

public class UserEmailChanged : HistoryEvent
{
  public Change<string> Address { get; }
  public Change<bool> IsVerified { get; }

  public UserEmailChanged(Change<string> address, Change<bool> isVerified)
  {
    Address = address;
    IsVerified = isVerified;
  }
}
