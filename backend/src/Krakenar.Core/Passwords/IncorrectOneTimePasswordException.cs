namespace Krakenar.Core.Passwords;

public sealed class IncorrectOneTimePasswordException : UnauthorizedException
{
  public IncorrectOneTimePasswordException(OneTimePassword oneTimePassword)
    : base("The specified One-Time Password (OTP) is incorrect.")
  {
    Data["RealmId"] = oneTimePassword.RealmId?.ToGuid();
    Data["OneTimePasswordId"] = oneTimePassword.EntityId;
  }
}
