namespace Krakenar.Core.Sessions;

public sealed class SessionIsNotPersistentException : UnauthorizedException
{
  public SessionIsNotPersistentException(Session session)
    : base("The specified session is not persistent.")
  {
    Data["RealmId"] = session.RealmId?.ToGuid();
    Data["SessionId"] = session.EntityId;
  }
}
