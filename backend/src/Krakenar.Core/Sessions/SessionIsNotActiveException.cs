namespace Krakenar.Core.Sessions;

public sealed class SessionIsNotActiveException : Exception
{
  public SessionIsNotActiveException(SessionAggregate session)
    : base("The specified session is not active.")
  {
    Data["RealmId"] = session.RealmId?.ToGuid();
    Data["SessionId"] = session.EntityId;
  }
}
