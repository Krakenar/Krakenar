namespace Krakenar.Core.Passwords;

public sealed class OneTimePasswordAlreadyUsedException : UnauthorizedException
{
  public OneTimePasswordAlreadyUsedException(OneTimePassword oneTimePassword)
    : base("The specified One-Time Password (OTP) has already been used.")
  {
    Data["RealmId"] = oneTimePassword.RealmId?.ToGuid();
    Data["OneTimePasswordId"] = oneTimePassword.EntityId;
  }
}
