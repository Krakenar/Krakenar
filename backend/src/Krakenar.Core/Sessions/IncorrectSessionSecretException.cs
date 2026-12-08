namespace Krakenar.Core.Sessions;

public sealed class IncorrectSessionSecretException : Exception
{
  public IncorrectSessionSecretException(Guid? realmId, Guid sessionId, string attemptedSecret)
    : base("The specified secret did not match the session.")
  {
    Data["RealmId"] = realmId;
    Data["SessionId"] = sessionId;
    Data["AttemptedSecret"] = attemptedSecret;
  }
}
