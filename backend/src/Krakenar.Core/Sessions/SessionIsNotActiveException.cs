namespace Krakenar.Core.Sessions;

public sealed class SessionIsNotActiveException : UnauthorizedException
{
  public SessionIsNotActiveException(Session session)
    : base("The specified session is not active.")
  {
    Data["RealmId"] = session.RealmId?.ToGuid();
    Data["SessionId"] = session.EntityId;
  }
}
