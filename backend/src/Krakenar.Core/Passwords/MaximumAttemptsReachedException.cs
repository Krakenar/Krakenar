namespace Krakenar.Core.Passwords;

public sealed class MaximumAttemptsReachedException : UnauthorizedException
{
  public MaximumAttemptsReachedException(OneTimePassword oneTimePassword)
    : base("The maximum number of attempts has been reached for this One-Time Password (OTP).")
  {
    Data["RealmId"] = oneTimePassword.RealmId?.ToGuid();
    Data["OneTimePasswordId"] = oneTimePassword.EntityId;
    Data["AttemptCount"] = oneTimePassword.AttemptCount;
  }
}
