namespace Krakenar.Core.Sessions;

public sealed class SessionNotFoundException : UnauthorizedException
{
  public SessionNotFoundException(SessionId sessionId)
    : base("The specified session was not found.")
  {
    Data["RealmId"] = sessionId.RealmId?.ToGuid();
    Data["SessionId"] = sessionId.EntityId;
  }
}
