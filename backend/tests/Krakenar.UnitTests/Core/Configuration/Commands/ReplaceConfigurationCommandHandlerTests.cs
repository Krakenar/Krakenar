using Krakenar.Contracts.Configuration;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Moq;

namespace Krakenar.Core.Configuration.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class ReplaceConfigurationCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IConfigurationQuerier> _configurationQuerier = new();
  private readonly Mock<IConfigurationRepository> _configurationRepository = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly ReplaceConfigurationCommandHandler _handler;

  public ReplaceConfigurationCommandHandlerTests()
  {
    _handler = new ReplaceConfigurationCommandHandler(
      _applicationContext.Object,
      _configurationQuerier.Object,
      _configurationRepository.Object,
      _permissionService.Object);
  }

  [Fact(DisplayName = "It should replace the configuration settings, save and return the DTO.")]
  public async Task Given_ValidPayload_When_HandleAsync_Then_Replaced()
  {
    ConfigurationAggregate configuration = ConfigurationAggregate.Initialize(new SigningKey(Guid.NewGuid().ToString("N")), new UniqueNameSettings(), new PasswordSettings());
    configuration.ClearChanges();

    ReplaceConfigurationPayload payload = new()
    {
      UniqueNameSettings = new UniqueNameSettingsDto("abc123"),
      PasswordSettings = new PasswordSettingsDto(12, 5, false, true, true, true, "PBKDF2")
    };
    ConfigurationDto expected = new();

    _configurationRepository.Setup(x => x.LoadAsync(_cancellationToken)).ReturnsAsync(configuration);
    _configurationQuerier.Setup(x => x.ReadAsync(configuration, _cancellationToken)).ReturnsAsync(expected);

    ConfigurationDto result = await _handler.HandleAsync(new ReplaceConfigurationCommand(payload), _cancellationToken);

    Assert.Same(expected, result);
    Assert.Equal("abc123", configuration.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(12, configuration.PasswordSettings.RequiredLength);
    Assert.Equal(5, configuration.PasswordSettings.RequiredUniqueChars);
    Assert.False(configuration.PasswordSettings.RequireNonAlphanumeric);

    _configurationRepository.Verify(x => x.SaveAsync(configuration, _cancellationToken), Times.Once);
    _configurationQuerier.Verify(x => x.ReadAsync(configuration, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is not valid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    ReplaceConfigurationPayload payload = new()
    {
      UniqueNameSettings = new UniqueNameSettingsDto(new string('a', 300)),
      PasswordSettings = new PasswordSettingsDto(1, 8, true, true, true, true, string.Empty)
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new ReplaceConfigurationCommand(payload), _cancellationToken));

    Assert.NotEmpty(exception.Errors);
    _configurationRepository.Verify(x => x.LoadAsync(It.IsAny<CancellationToken>()), Times.Never);
    _configurationRepository.Verify(x => x.SaveAsync(It.IsAny<ConfigurationAggregate>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should reject a null payload.")]
  public async Task Given_NullPayload_When_HandleAsync_Then_InvalidOperationException()
  {
    var exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new ReplaceConfigurationCommand(null!), _cancellationToken));

    Assert.Equal("Cannot pass a null model to Validate/ValidateAsync. The root model must be non-null.", exception.Message);
    _configurationRepository.Verify(x => x.LoadAsync(It.IsAny<CancellationToken>()), Times.Never);
  }
}
