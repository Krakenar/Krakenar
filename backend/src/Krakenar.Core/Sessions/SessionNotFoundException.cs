namespace Krakenar.Core.Sessions;

public sealed class SessionNotFoundException : Exception
{
  public SessionNotFoundException(Guid? realmId, Guid sessionId, string propertyName)
    : base("The specified session could not be found.")
  {
    Data["RealmId"] = realmId;
    Data["SessionId"] = sessionId;
    Data["PropertyName"] = propertyName;
  }
}
