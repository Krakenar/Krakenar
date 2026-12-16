namespace Krakenar.Core.Passwords;

public sealed class OneTimePasswordIsExpiredException : UnauthorizedException
{
  public OneTimePasswordIsExpiredException(OneTimePassword oneTimePassword)
    : base("The specified One-Time Password (OTP) is expired.")
  {
    Data["RealmId"] = oneTimePassword.RealmId?.ToGuid();
    Data["OneTimePasswordId"] = oneTimePassword.EntityId;
    Data["ExpiresOn"] = oneTimePassword.ExpiresOn;
  }
}
