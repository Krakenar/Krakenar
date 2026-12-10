using Krakenar.Contracts.Configuration;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Moq;

namespace Krakenar.Core.Configuration.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateConfigurationCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IConfigurationQuerier> _configurationQuerier = new();
  private readonly Mock<IConfigurationRepository> _configurationRepository = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly UpdateConfigurationCommandHandler _handler;

  public UpdateConfigurationCommandHandlerTests()
  {
    _handler = new UpdateConfigurationCommandHandler(
      _applicationContext.Object,
      _configurationQuerier.Object,
      _configurationRepository.Object,
      _permissionService.Object);
  }

  [Fact(DisplayName = "It should update only the provided settings and return the DTO.")]
  public async Task Given_PartialPayload_When_HandleAsync_Then_Updated()
  {
    PasswordSettings initialPasswordSettings = new(10, 4, true, true, true, true, "PBKDF2");
    ConfigurationAggregate configuration = ConfigurationAggregate.Initialize(new SigningKey(Guid.NewGuid().ToString("N")), new UniqueNameSettings("abc"), initialPasswordSettings);
    configuration.ClearChanges();

    UpdateConfigurationPayload payload = new()
    {
      UniqueNameSettings = new UniqueNameSettingsDto("xyz"),
      PasswordSettings = null
    };
    ConfigurationDto expected = new();

    _configurationRepository.Setup(x => x.LoadAsync(_cancellationToken)).ReturnsAsync(configuration);
    _configurationQuerier.Setup(x => x.ReadAsync(configuration, _cancellationToken)).ReturnsAsync(expected);

    ConfigurationDto result = await _handler.HandleAsync(new UpdateConfigurationCommand(payload), _cancellationToken);

    Assert.Same(expected, result);
    Assert.Equal("xyz", configuration.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(initialPasswordSettings, configuration.PasswordSettings);

    _configurationRepository.Verify(x => x.SaveAsync(configuration, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should keep the configuration unchanged when both settings are null.")]
  public async Task Given_EmptyPayload_When_HandleAsync_Then_Unchanged()
  {
    UniqueNameSettings initialUniqueName = new("abc");
    PasswordSettings initialPassword = new();
    ConfigurationAggregate configuration = ConfigurationAggregate.Initialize(new SigningKey(Guid.NewGuid().ToString("N")), initialUniqueName, initialPassword);
    configuration.ClearChanges();

    ConfigurationDto expected = new();
    _configurationRepository.Setup(x => x.LoadAsync(_cancellationToken)).ReturnsAsync(configuration);
    _configurationQuerier.Setup(x => x.ReadAsync(configuration, _cancellationToken)).ReturnsAsync(expected);

    ConfigurationDto result = await _handler.HandleAsync(new UpdateConfigurationCommand(new UpdateConfigurationPayload()), _cancellationToken);

    Assert.Same(expected, result);
    Assert.Equal(initialUniqueName, configuration.UniqueNameSettings);
    Assert.Equal(initialPassword, configuration.PasswordSettings);
    Assert.Empty(configuration.Changes);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is not valid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    UpdateConfigurationPayload payload = new()
    {
      PasswordSettings = new PasswordSettingsDto(1, 8, true, true, true, true, string.Empty)
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new UpdateConfigurationCommand(payload), _cancellationToken));

    Assert.NotEmpty(exception.Errors);
    _configurationRepository.Verify(x => x.LoadAsync(It.IsAny<CancellationToken>()), Times.Never);
    _configurationRepository.Verify(x => x.SaveAsync(It.IsAny<ConfigurationAggregate>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should reject a null payload.")]
  public async Task Given_NullPayload_When_HandleAsync_Then_InvalidOperationException()
  {
    var exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new UpdateConfigurationCommand(null!), _cancellationToken));

    Assert.Equal("Cannot pass a null model to Validate/ValidateAsync. The root model must be non-null.", exception.Message);
    _configurationRepository.Verify(x => x.LoadAsync(It.IsAny<CancellationToken>()), Times.Never);
  }
}
