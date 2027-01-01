using FluentValidation;
using Krakenar.Builders;
using Krakenar.Core.Actors;
using Krakenar.Core.Localization;
using Krakenar.Core.Passwords;
using Krakenar.Core.Settings;
using Krakenar.Core.Users;
using Moq;

namespace Krakenar.Core.Platform.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class InitializePlatformCommandHandlerTests
{
  private const string StrongPassword = "Abcd12!@";

  private readonly CancellationToken _cancellationToken;
  private readonly DateTime _now = new(2026, 12, 13, 19, 0, 0, DateTimeKind.Utc);
  private readonly ActingParty _party;

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<ILanguageManager> _languageManager = new();
  private readonly Mock<ILanguageQuerier> _languageQuerier = new();
  private readonly Mock<IPasswordManager> _passwordManager = new();
  private readonly Mock<IUserManager> _userManager = new();
  private readonly Mock<IUserQuerier> _userQuerier = new();

  private readonly InitializePlatformCommandHandler _handler;

  public InitializePlatformCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new InitializePlatformCommandHandler(
      _applicationContext.Object,
      _languageManager.Object,
      _languageQuerier.Object,
      _passwordManager.Object,
      _userManager.Object,
      _userQuerier.Object);

    _party = new ActingPartyBuilder().WithPrincipal(ActorId.System).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(new UniqueNameSettings());
    _applicationContext.SetupGet(x => x.PasswordSettings).Returns(new PasswordSettings());
    _languageQuerier.Setup(x => x.DefaultExistsAsync(_cancellationToken)).ReturnsAsync(false);
    _userQuerier.Setup(x => x.AnyAsync(_cancellationToken)).ReturnsAsync(false);
    _languageManager.Setup(x => x.SaveAsync(It.IsAny<Language>(), _cancellationToken)).Returns(Task.CompletedTask);
    _userManager.Setup(x => x.SaveAsync(It.IsAny<User>(), _cancellationToken)).Returns(Task.CompletedTask);
    _passwordManager.Setup(x => x.ValidateAndHash(StrongPassword)).Returns(new FakePassword("hashed", StrongPassword));
  }

  [Fact(DisplayName = "HandleAsync: it should create the default language and the first user.")]
  public async Task Given_EmptyPlatform_When_HandleAsync_Then_LanguageAndUserCreated()
  {
    Language? savedLanguage = null;
    User? savedUser = null;
    _languageManager.Setup(x => x.SaveAsync(It.IsAny<Language>(), _cancellationToken))
      .Callback<Language, CancellationToken>((language, _) => savedLanguage = language)
      .Returns(Task.CompletedTask);
    _userManager.Setup(x => x.SaveAsync(It.IsAny<User>(), _cancellationToken))
      .Callback<User, CancellationToken>((user, _) => savedUser = user)
      .Returns(Task.CompletedTask);

    await _handler.HandleAsync(new InitializePlatformCommand("en", "admin", StrongPassword), _cancellationToken);

    Assert.NotNull(savedLanguage);
    Assert.True(savedLanguage.IsDefault);
    Assert.Equal("en", savedLanguage.Locale.Code);
    Assert.Null(savedLanguage.RealmId);
    Assert.Equal(_now, savedLanguage.CreatedOn);
    Assert.Equal(ActorId.System, savedLanguage.CreatedBy);

    Assert.NotNull(savedUser);
    Assert.Equal("admin", savedUser.UniqueName.Value);
    Assert.True(savedUser.HasPassword);
    Assert.Equal("hashed", savedUser.PasswordHash);
    Assert.Null(savedUser.RealmId);
    Assert.Equal(_now, savedUser.CreatedOn);
    _passwordManager.Verify(x => x.ValidateAndHash(StrongPassword), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should skip language creation when a default language already exists.")]
  public async Task Given_DefaultLanguageExists_When_HandleAsync_Then_LanguageNotSaved()
  {
    _languageQuerier.Setup(x => x.DefaultExistsAsync(_cancellationToken)).ReturnsAsync(true);

    await _handler.HandleAsync(new InitializePlatformCommand("fr-CA", "admin", StrongPassword), _cancellationToken);

    _languageManager.Verify(x => x.SaveAsync(It.IsAny<Language>(), It.IsAny<CancellationToken>()), Times.Never);
    _userManager.Verify(x => x.SaveAsync(It.IsAny<User>(), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should skip user creation when a user already exists.")]
  public async Task Given_UsersExist_When_HandleAsync_Then_UserNotSaved()
  {
    _userQuerier.Setup(x => x.AnyAsync(_cancellationToken)).ReturnsAsync(true);

    await _handler.HandleAsync(new InitializePlatformCommand("en", "admin", StrongPassword), _cancellationToken);

    _userManager.Verify(x => x.SaveAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    _passwordManager.Verify(x => x.ValidateAndHash(It.IsAny<string>()), Times.Never);
    _languageManager.Verify(x => x.SaveAsync(It.IsAny<Language>(), _cancellationToken), Times.Once);
  }

  [Theory(DisplayName = "HandleAsync: it should skip user creation when username or password is missing.")]
  [InlineData(null, null)]
  [InlineData("   ", "   ")]
  public async Task Given_MissingCredentials_When_HandleAsync_Then_UserNotSaved(string? username, string? password)
  {
    await _handler.HandleAsync(new InitializePlatformCommand("en", username, password), _cancellationToken);

    _userQuerier.Verify(x => x.AnyAsync(It.IsAny<CancellationToken>()), Times.Never);
    _userManager.Verify(x => x.SaveAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    _languageManager.Verify(x => x.SaveAsync(It.IsAny<Language>(), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when DefaultLocale is invalid.")]
  public async Task Given_InvalidLocale_When_HandleAsync_Then_ValidationException()
  {
    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new InitializePlatformCommand("not-a-locale", null, null), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(InitializePlatformCommand.DefaultLocale));
    _languageQuerier.Verify(x => x.DefaultExistsAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when username is set without a password.")]
  public async Task Given_UsernameWithoutPassword_When_HandleAsync_Then_ValidationException()
  {
    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new InitializePlatformCommand("en", "admin", null), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(InitializePlatformCommand.Password));
    _userManager.Verify(x => x.SaveAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when password is set without a username.")]
  public async Task Given_PasswordWithoutUsername_When_HandleAsync_Then_ValidationException()
  {
    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new InitializePlatformCommand("en", null, StrongPassword), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(InitializePlatformCommand.Username));
    _userManager.Verify(x => x.SaveAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
