using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Passwords;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Krakenar.Core.Users;
using Moq;

namespace Krakenar.Core.Passwords.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOneTimePasswordCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IOneTimePasswordQuerier> _oneTimePasswordQuerier = new();
  private readonly Mock<IOneTimePasswordRepository> _oneTimePasswordRepository = new();
  private readonly Mock<IPasswordManager> _passwordManager = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IUserManager> _userManager = new();

  private readonly CreateOneTimePasswordCommandHandler _handler;
  private readonly ActingParty _party;

  public CreateOneTimePasswordCommandHandlerTests()
  {
    _handler = new CreateOneTimePasswordCommandHandler(
      _applicationContext.Object,
      _oneTimePasswordQuerier.Object,
      _oneTimePasswordRepository.Object,
      _passwordManager.Object,
      _permissionService.Object,
      _userManager.Object);

    _party = new ActingPartyBuilder().WithPrincipal(ActorId.System).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.RealmId).Returns((RealmId?)null);
    _applicationContext.SetupGet(x => x.Timestamp).Returns(DateTime.UtcNow);
    _permissionService.Setup(x => x.CheckAsync(Actions.CreateOneTimePassword, _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "It should create an OTP with default characters and length and return the generated password.")]
  public async Task Given_DefaultPayload_When_HandleAsync_Then_CreatedWithPassword()
  {
    FakePassword password = new("hashed", "123456");
    _passwordManager
      .Setup(x => x.Generate(It.IsAny<int>(), out It.Ref<string>.IsAny))
      .Returns((int _, out string generated) =>
      {
        generated = "123456";
        return password;
      });

    OneTimePassword? saved = null;
    _oneTimePasswordRepository.Setup(x => x.SaveAsync(It.IsAny<OneTimePassword>(), _cancellationToken))
      .Callback<OneTimePassword, CancellationToken>((otp, _) => saved = otp)
      .Returns(Task.CompletedTask);
    _oneTimePasswordQuerier.Setup(x => x.ReadAsync(It.IsAny<OneTimePassword>(), _cancellationToken))
      .ReturnsAsync((OneTimePassword otp, CancellationToken _) => new OneTimePasswordDto { Id = otp.EntityId });

    CreateOneTimePasswordPayload payload = new()
    {
      ExpiresOn = DateTime.UtcNow.AddMinutes(5),
      MaximumAttempts = 3,
      CustomAttributes = [new CustomAttributeDto("purpose", "login")]
    };

    OneTimePasswordDto result = await _handler.HandleAsync(new CreateOneTimePasswordCommand(payload), _cancellationToken);

    Assert.Equal("123456", result.Password);
    Assert.NotNull(saved);
    Assert.Equal(3, saved.MaximumAttempts);
    Assert.Equal("login", saved.CustomAttributes[new Identifier("purpose")].Value);
    _permissionService.Verify(x => x.CheckAsync(Actions.CreateOneTimePassword, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    CreateOneTimePasswordPayload payload = new()
    {
      Characters = "   ",
      Length = 0,
      ExpiresOn = DateTime.UtcNow.AddMinutes(-1),
      MaximumAttempts = 0,
      CustomAttributes = [new CustomAttributeDto("123_invalid", string.Empty)]
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOneTimePasswordCommand(payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.PropertyName == "Length");
    Assert.Contains(exception.Errors, e => e.PropertyName.StartsWith("ExpiresOn"));
    Assert.Contains(exception.Errors, e => e.PropertyName == "MaximumAttempts");
    Assert.Contains(exception.Errors, e => e.PropertyName == "CustomAttributes[0].Key");
    _oneTimePasswordRepository.Verify(x => x.SaveAsync(It.IsAny<OneTimePassword>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the specified user is not found.")]
  public async Task Given_UnknownUser_When_HandleAsync_Then_EntityNotFoundException()
  {
    _userManager.Setup(x => x.ResolveAsync("missing", _cancellationToken)).ReturnsAsync((User?)null);

    CreateOneTimePasswordPayload payload = new() { User = "missing" };

    var exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new CreateOneTimePasswordCommand(payload), _cancellationToken));

    Assert.Equal(User.EntityType, exception.Data["EntityType"]);
    Assert.Equal("missing", exception.Data["AttemptedValue"]);
    _oneTimePasswordRepository.Verify(x => x.SaveAsync(It.IsAny<OneTimePassword>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not create an OTP when permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotSaved()
  {
    _permissionService.Setup(x => x.CheckAsync(Actions.CreateOneTimePassword, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.CreateOneTimePassword, entity: null, realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new CreateOneTimePasswordCommand(new CreateOneTimePasswordPayload()), _cancellationToken));

    _oneTimePasswordRepository.Verify(x => x.SaveAsync(It.IsAny<OneTimePassword>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
