namespace Krakenar.Core.Sessions;

public sealed class SessionIsNotPersistentException : Exception
{
  public SessionIsNotPersistentException(SessionAggregate session)
    : base("The specified session is not persistent.")
  {
    Data["RealmId"] = session.RealmId?.ToGuid();
    Data["SessionId"] = session.EntityId;
  }
}
