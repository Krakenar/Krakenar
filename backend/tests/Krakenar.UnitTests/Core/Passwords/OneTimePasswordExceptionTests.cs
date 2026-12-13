namespace Krakenar.Core.Passwords;

[Trait(Traits.Category, Categories.Unit)]
public class OneTimePasswordExceptionTests
{
  [Fact(DisplayName = "IncorrectOneTimePasswordException: it should set realm and OTP identifiers.")]
  public void Given_Otp_When_IncorrectException_Then_DataSet()
  {
    OneTimePassword otp = new(OneTimePasswordId.NewId(null), new FakePassword("hash"));

    IncorrectOneTimePasswordException exception = new(otp);

    Assert.Null(exception.Data["RealmId"]);
    Assert.Equal(otp.EntityId, exception.Data["OneTimePasswordId"]);
  }

  [Fact(DisplayName = "MaximumAttemptsReachedException: it should set attempt count.")]
  public void Given_Otp_When_MaxAttemptsException_Then_DataSet()
  {
    OneTimePassword otp = new(OneTimePasswordId.NewId(null), new FakePassword("hash"), maximumAttempts: 1);
    otp.Fail();

    MaximumAttemptsReachedException exception = new(otp);

    Assert.Equal(1, exception.Data["AttemptCount"]);
    Assert.Equal(otp.EntityId, exception.Data["OneTimePasswordId"]);
  }

  [Fact(DisplayName = "OneTimePasswordIsExpiredException: it should set ExpiresOn.")]
  public void Given_ExpiredOtp_When_ExpiredException_Then_DataSet()
  {
    DateTime expiresOn = DateTime.UtcNow.AddMilliseconds(50);
    OneTimePassword otp = new(OneTimePasswordId.NewId(null), new FakePassword("hash"), expiresOn: expiresOn);
    Thread.Sleep(100);

    OneTimePasswordIsExpiredException exception = Assert.Throws<OneTimePasswordIsExpiredException>(() => otp.Fail());

    Assert.Equal(expiresOn, exception.Data["ExpiresOn"]);
    Assert.Equal(otp.EntityId, exception.Data["OneTimePasswordId"]);
  }

  [Fact(DisplayName = "OneTimePasswordAlreadyUsedException: it should set OTP identifiers.")]
  public void Given_UsedOtp_When_AlreadyUsedException_Then_DataSet()
  {
    OneTimePassword otp = new(OneTimePasswordId.NewId(null), new FakePassword("hash"));
    otp.Succeed();

    OneTimePasswordAlreadyUsedException exception = new(otp);

    Assert.Equal(otp.EntityId, exception.Data["OneTimePasswordId"]);
  }
}