namespace Krakenar.Core.Sessions;

public sealed class IncorrectSessionSecretException : UnauthorizedException
{
  public IncorrectSessionSecretException(Session session)
    : base("The specified secret did not match the session.")
  {
    Data["RealmId"] = session.RealmId?.ToGuid();
    Data["SessionId"] = session.EntityId;
  }
}
