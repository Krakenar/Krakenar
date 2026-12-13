using Bogus;
using Krakenar.Builders;
using Krakenar.Core.Actors;
using Krakenar.Core.Passwords.Events;
using Krakenar.Core.Realms;
using Krakenar.Core.Users;

namespace Krakenar.Core.Passwords;

[Trait(Traits.Category, Categories.Unit)]
public class OneTimePasswordTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "Constructor: it should create an OTP with user, expiration, maximum attempts, and custom attributes.")]
  public void Given_ValidArguments_When_Constructed_Then_Created()
  {
    Realm realm = new RealmBuilder().Build();
    User user = new UserBuilder().WithRealm(realm).WithUniqueName("ada").Build();
    Guid id = _faker.Random.Guid();
    OneTimePasswordId otpId = new(realm.Id, id);
    DateTime expiresOn = DateTime.UtcNow.AddMinutes(10);
    DateTime createdOn = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
    ActingParty party = new ActingPartyBuilder().WithPrincipal(ActorId.System).Build();
    Dictionary<Identifier, CustomAttributeValue> customAttributes = new()
    {
      [new Identifier("purpose")] = new CustomAttributeValue("mfa")
    };

    OneTimePassword otp = new(otpId, new FakePassword("hashed"), user, expiresOn, maximumAttempts: 3, customAttributes, createdOn, party);

    Assert.Equal(otpId, otp.Id);
    Assert.Equal(realm.Id, otp.RealmId);
    Assert.Equal(id, otp.EntityId);
    Assert.Equal("hashed", otp.PasswordHash);
    Assert.Equal(user.Id, otp.UserId);
    Assert.Equal(expiresOn, otp.ExpiresOn);
    Assert.Equal(3, otp.MaximumAttempts);
    Assert.Equal(0, otp.AttemptCount);
    Assert.False(otp.HasReachedMaximumAttempts);
    Assert.False(otp.HasValidationSucceeded);
    Assert.Equal("mfa", otp.CustomAttributes[new Identifier("purpose")].Value);
    Assert.Equal(1, otp.Version);
    Assert.False(otp.IsDeleted);
    Assert.Equal(createdOn, otp.CreatedOn);
    Assert.Equal(ActorId.System, otp.CreatedBy);

    EntityKey entityKey = otp.GetEntityKey();
    Assert.Equal(OneTimePassword.EntityType, entityKey.Type);
    Assert.Equal(id, entityKey.Id);
    Assert.Equal(realm.Id, entityKey.RealmId);
    Assert.IsType<OneTimePasswordCreated>(Assert.Single(otp.Changes));
  }

  [Fact(DisplayName = "Constructor: it should throw RealmMismatchException when the user belongs to another realm.")]
  public void Given_DifferentRealmUser_When_Constructed_Then_RealmMismatchException()
  {
    Realm otpRealm = new RealmBuilder().Build();
    Realm userRealm = new RealmBuilder().Build();
    User user = new UserBuilder().WithRealm(userRealm).WithUniqueName("ada").Build();

    Assert.Throws<RealmMismatchException>(() => new OneTimePassword(OneTimePasswordId.NewId(otpRealm.Id), new FakePassword("hashed"), user));
  }

  [Fact(DisplayName = "Constructor: it should throw ArgumentOutOfRangeException when ExpiresOn is not in the future.")]
  public void Given_PastExpiresOn_When_Constructed_Then_ArgumentOutOfRangeException()
  {
    var exception = Assert.Throws<ArgumentOutOfRangeException>(
      () => new OneTimePassword(OneTimePasswordId.NewId(null), new FakePassword("hashed"), expiresOn: DateTime.UtcNow.AddSeconds(-1)));

    Assert.Equal("expiresOn", exception.ParamName);
  }

  [Theory(DisplayName = "Constructor: it should throw ArgumentOutOfRangeException when MaximumAttempts is less than 1.")]
  [InlineData(0)]
  [InlineData(-1)]
  public void Given_InvalidMaximumAttempts_When_Constructed_Then_ArgumentOutOfRangeException(int maximumAttempts)
  {
    var exception = Assert.Throws<ArgumentOutOfRangeException>(
      () => new OneTimePassword(OneTimePasswordId.NewId(null), new FakePassword("hashed"), maximumAttempts: maximumAttempts));

    Assert.Equal("maximumAttempts", exception.ParamName);
  }

  [Fact(DisplayName = "IsExpired: it should evaluate null, future, exact boundary, and past moments.")]
  public void Given_ExpiresOn_When_IsExpired_Then_EvaluatedAtBoundary()
  {
    DateTime expiresOn = DateTime.UtcNow.AddMinutes(5);
    OneTimePassword noExpiry = new(OneTimePasswordId.NewId(null), new FakePassword("hashed"));
    OneTimePassword withExpiry = new(OneTimePasswordId.NewId(null), new FakePassword("hashed"), expiresOn: expiresOn);

    Assert.False(noExpiry.IsExpired(expiresOn.AddHours(1)));
    Assert.False(withExpiry.IsExpired(expiresOn.AddSeconds(-1)));
    Assert.True(withExpiry.IsExpired(expiresOn));
    Assert.True(withExpiry.IsExpired(expiresOn.AddSeconds(1)));
  }

  [Fact(DisplayName = "Succeed: it should mark validation succeeded, increment attempts, and merge custom attributes.")]
  public void Given_ValidOtp_When_Succeed_Then_SucceededAndAttributesMerged()
  {
    Dictionary<Identifier, CustomAttributeValue> initial = new()
    {
      [new Identifier("purpose")] = new CustomAttributeValue("mfa"),
      [new Identifier("channel")] = new CustomAttributeValue("sms")
    };
    OneTimePassword otp = new(OneTimePasswordId.NewId(null), new FakePassword("hashed"), customAttributes: initial);
    otp.ClearChanges();

    Dictionary<Identifier, CustomAttributeValue> merged = new()
    {
      [new Identifier("channel")] = new CustomAttributeValue("email"),
      [new Identifier("ip")] = new CustomAttributeValue("127.0.0.1")
    };
    otp.Succeed(merged);

    Assert.True(otp.HasValidationSucceeded);
    Assert.Equal(1, otp.AttemptCount);
    Assert.Equal("mfa", otp.CustomAttributes[new Identifier("purpose")].Value);
    Assert.Equal("email", otp.CustomAttributes[new Identifier("channel")].Value);
    Assert.Equal("127.0.0.1", otp.CustomAttributes[new Identifier("ip")].Value);
    Assert.IsType<OneTimePasswordValidationSucceeded>(Assert.Single(otp.Changes));

    Assert.Throws<OneTimePasswordAlreadyUsedException>(() => otp.Succeed());
    Assert.Throws<OneTimePasswordAlreadyUsedException>(() => otp.Fail());
  }

  [Fact(DisplayName = "Fail: it should increment attempts and throw MaximumAttemptsReachedException once limit is reached.")]
  public void Given_MaximumAttempts_When_Fail_Then_LimitEnforced()
  {
    OneTimePassword otp = new(OneTimePasswordId.NewId(null), new FakePassword("hashed"), maximumAttempts: 2);
    otp.ClearChanges();

    otp.Fail();
    Assert.Equal(1, otp.AttemptCount);
    Assert.False(otp.HasReachedMaximumAttempts);
    Assert.IsType<OneTimePasswordValidationFailed>(Assert.Single(otp.Changes));

    otp.Fail();
    Assert.Equal(2, otp.AttemptCount);
    Assert.True(otp.HasReachedMaximumAttempts);

    Assert.Throws<MaximumAttemptsReachedException>(() => otp.Fail());
    Assert.Throws<MaximumAttemptsReachedException>(() => otp.Succeed());
  }

  [Fact(DisplayName = "Fail/Succeed: it should throw OneTimePasswordIsExpiredException when ExpiresOn has passed.")]
  public void Given_ExpiredOtp_When_FailOrSucceed_Then_OneTimePasswordIsExpiredException()
  {
    OneTimePassword otp = new(
      OneTimePasswordId.NewId(null),
      new FakePassword("hashed"),
      expiresOn: DateTime.UtcNow.AddMilliseconds(50));
    Thread.Sleep(100);

    Assert.Throws<OneTimePasswordIsExpiredException>(() => otp.Fail());
    Assert.Throws<OneTimePasswordIsExpiredException>(() => otp.Succeed());
  }

  [Fact(DisplayName = "Delete: it should delete the OTP once.")]
  public void Given_Otp_When_Delete_Then_DeletedOnce()
  {
    OneTimePassword otp = new(OneTimePasswordId.NewId(null), new FakePassword("hashed"));
    otp.ClearChanges();

    otp.Delete();
    Assert.True(otp.IsDeleted);
    Assert.IsType<OneTimePasswordDeleted>(Assert.Single(otp.Changes));

    otp.ClearChanges();
    otp.Delete();
    Assert.False(otp.HasChanges);
  }
}
