namespace Krakenar.Core.Sessions;

public sealed class SessionIsNotActiveException : Exception
{
  public SessionIsNotActiveException(Guid? realmId, Guid sessionId)
    : base("The specified session is not active.")
  {
    Data["RealmId"] = realmId;
    Data["SessionId"] = sessionId;
  }
}
