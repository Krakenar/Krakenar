namespace Krakenar.Core.Sessions;

public sealed class IncorrectSessionSecretException : Exception
{
  public IncorrectSessionSecretException(SessionAggregate session)
    : base("The specified secret did not match the session.")
  {
    Data["RealmId"] = session.RealmId?.ToGuid();
    Data["SessionId"] = session.EntityId;
  }
}
