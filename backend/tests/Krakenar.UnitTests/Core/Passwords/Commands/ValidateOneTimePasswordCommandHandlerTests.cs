using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Passwords;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Moq;

namespace Krakenar.Core.Passwords.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class ValidateOneTimePasswordCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IOneTimePasswordQuerier> _oneTimePasswordQuerier = new();
  private readonly Mock<IOneTimePasswordRepository> _oneTimePasswordRepository = new();
  private readonly Mock<IPasswordManager> _passwordManager = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly ValidateOneTimePasswordCommandHandler _validateHandler;

  public ValidateOneTimePasswordCommandHandlerTests()
  {
    _validateHandler = new ValidateOneTimePasswordCommandHandler(
      _applicationContext.Object,
      _oneTimePasswordQuerier.Object,
      _oneTimePasswordRepository.Object,
      _passwordManager.Object,
      _permissionService.Object);

    _applicationContext.SetupGet(x => x.Party).Returns(new ActingPartyBuilder().WithPrincipal(ActorId.System).Build());
    _applicationContext.SetupGet(x => x.RealmId).Returns((RealmId?)null);
    _applicationContext.SetupGet(x => x.Timestamp).Returns(DateTime.UtcNow);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "Validate: it should succeed, merge custom attributes, and return the DTO.")]
  public async Task Given_CorrectPassword_When_Validate_Then_SucceededAndMerged()
  {
    Dictionary<Identifier, CustomAttributeValue> initial = new()
    {
      [new Identifier("purpose")] = new CustomAttributeValue("mfa")
    };
    OneTimePassword otp = new(OneTimePasswordId.NewId(null), new FakePassword("hashed"), customAttributes: initial);
    OneTimePasswordDto dto = new() { Id = otp.EntityId, HasValidationSucceeded = true };

    _oneTimePasswordRepository.Setup(x => x.LoadAsync(otp.Id, _cancellationToken)).ReturnsAsync(otp);
    _passwordManager.Setup(x => x.Verify("123456", "hashed")).Returns(true);
    _oneTimePasswordQuerier.Setup(x => x.ReadAsync(otp, _cancellationToken)).ReturnsAsync(dto);

    ValidateOneTimePasswordPayload payload = new("123456")
    {
      CustomAttributes = [new CustomAttributeDto("ip", "127.0.0.1")]
    };

    OneTimePasswordDto result = await _validateHandler.HandleAsync(new ValidateOneTimePasswordCommand(otp.EntityId, payload), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(otp.HasValidationSucceeded);
    Assert.Equal("mfa", otp.CustomAttributes[new Identifier("purpose")].Value);
    Assert.Equal("127.0.0.1", otp.CustomAttributes[new Identifier("ip")].Value);
    _oneTimePasswordRepository.Verify(x => x.SaveAsync(otp, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "Validate: it should record a failed attempt and throw IncorrectOneTimePasswordException.")]
  public async Task Given_WrongPassword_When_Validate_Then_FailedAndThrows()
  {
    OneTimePassword otp = new(OneTimePasswordId.NewId(null), new FakePassword("hashed"));
    _oneTimePasswordRepository.Setup(x => x.LoadAsync(otp.Id, _cancellationToken)).ReturnsAsync(otp);
    _passwordManager.Setup(x => x.Verify("000000", "hashed")).Returns(false);

    await Assert.ThrowsAsync<IncorrectOneTimePasswordException>(
      () => _validateHandler.HandleAsync(new ValidateOneTimePasswordCommand(otp.EntityId, new ValidateOneTimePasswordPayload("000000")), _cancellationToken));

    Assert.Equal(1, otp.AttemptCount);
    Assert.False(otp.HasValidationSucceeded);
    _oneTimePasswordRepository.Verify(x => x.SaveAsync(otp, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "Validate: it should throw ValidationException when the payload is invalid.")]
  public async Task Given_InvalidPayload_When_Validate_Then_ValidationException()
  {
    ValidateOneTimePasswordPayload payload = new("   ")
    {
      CustomAttributes = [new CustomAttributeDto("123_invalid", string.Empty)]
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _validateHandler.HandleAsync(new ValidateOneTimePasswordCommand(Guid.NewGuid(), payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.PropertyName == "Password");
    Assert.Contains(exception.Errors, e => e.PropertyName == "CustomAttributes[0].Key");
  }

  [Fact(DisplayName = "Validate: it should throw OneTimePasswordIsExpiredException when the OTP is expired.")]
  public async Task Given_ExpiredOtp_When_Validate_Then_OneTimePasswordIsExpiredException()
  {
    OneTimePassword otp = new(
      OneTimePasswordId.NewId(null),
      new FakePassword("hashed"),
      expiresOn: DateTime.UtcNow.AddMilliseconds(50));
    await Task.Delay(100);
    _oneTimePasswordRepository.Setup(x => x.LoadAsync(otp.Id, _cancellationToken)).ReturnsAsync(otp);
    _passwordManager.Setup(x => x.Verify("123456", "hashed")).Returns(false);

    await Assert.ThrowsAsync<OneTimePasswordIsExpiredException>(
      () => _validateHandler.HandleAsync(new ValidateOneTimePasswordCommand(otp.EntityId, new ValidateOneTimePasswordPayload("123456")), _cancellationToken));

    _oneTimePasswordRepository.Verify(x => x.SaveAsync(It.IsAny<OneTimePassword>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "Validate: it should throw EntityNotFoundException when the OTP is not found.")]
  public async Task Given_MissingOtp_When_Validate_Then_EntityNotFoundException()
  {
    _oneTimePasswordRepository.Setup(x => x.LoadAsync(It.IsAny<OneTimePasswordId>(), _cancellationToken)).ReturnsAsync((OneTimePassword?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _validateHandler.HandleAsync(new ValidateOneTimePasswordCommand(Guid.NewGuid(), new ValidateOneTimePasswordPayload("123456")), _cancellationToken));
  }
}
