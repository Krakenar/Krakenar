namespace Krakenar.Core.Users.Events;

public sealed class UserPasswordReset : HistoryEvent
{
  public string PasswordHash { get; }

  public UserPasswordReset(string passwordHash)
  {
    PasswordHash = passwordHash;
  }
}
