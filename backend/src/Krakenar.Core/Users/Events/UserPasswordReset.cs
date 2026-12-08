namespace Krakenar.Core.Users.Events;

public class UserPasswordReset : HistoryEvent
{
  public string PasswordHash { get; }

  public UserPasswordReset(string passwordHash)
  {
    PasswordHash = passwordHash;
  }
}
