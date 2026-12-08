namespace Krakenar.Core.Users.Events;

public class UserPasswordChanged : HistoryEvent
{
  public string PasswordHash { get; }

  public UserPasswordChanged(string passwordHash)
  {
    PasswordHash = passwordHash;
  }
}
