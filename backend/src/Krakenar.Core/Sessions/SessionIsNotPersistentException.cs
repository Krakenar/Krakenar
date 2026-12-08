namespace Krakenar.Core.Sessions;

public sealed class SessionIsNotPersistentException : Exception
{
  public SessionIsNotPersistentException(Guid? realmId, Guid sessionId)
    : base("The specified session is not persistent.")
  {
    Data["RealmId"] = realmId;
    Data["SessionId"] = sessionId;
  }
}
