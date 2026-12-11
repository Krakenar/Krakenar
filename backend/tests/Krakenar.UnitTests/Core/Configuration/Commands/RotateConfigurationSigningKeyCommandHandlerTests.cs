using Krakenar.Contracts.Configuration;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Moq;

namespace Krakenar.Core.Configuration.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class RotateConfigurationSigningKeyCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IConfigurationQuerier> _configurationQuerier = new();
  private readonly Mock<IConfigurationRepository> _configurationRepository = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<ITokenManager> _tokenManager = new();

  private readonly RotateConfigurationSigningKeyCommandHandler _handler;

  public RotateConfigurationSigningKeyCommandHandlerTests()
  {
    _handler = new RotateConfigurationSigningKeyCommandHandler(
      _applicationContext.Object,
      _configurationQuerier.Object,
      _configurationRepository.Object,
      _permissionService.Object,
      _tokenManager.Object);
  }

  [Fact(DisplayName = "It should rotate the signing key, save the configuration and return the DTO.")]
  public async Task Given_Configuration_When_HandleAsync_Then_SigningKeyRotated()
  {
    SigningKey initialKey = new(Guid.NewGuid().ToString("N"));
    ConfigurationAggregate configuration = ConfigurationAggregate.Initialize(initialKey, new UniqueNameSettings(), new PasswordSettings());
    configuration.ClearChanges();

    SigningKey newKey = new(Guid.NewGuid().ToString("N"));
    DateTime timestamp = new(2026, 12, 9, 15, 0, 0, DateTimeKind.Utc);
    ConfigurationDto expected = new();

    _configurationRepository.Setup(x => x.LoadAsync(_cancellationToken)).ReturnsAsync(configuration);
    _tokenManager.Setup(x => x.GenerateSigningKey()).Returns(newKey);
    _applicationContext.SetupGet(x => x.Timestamp).Returns(timestamp);
    _configurationQuerier.Setup(x => x.ReadAsync(configuration, _cancellationToken)).ReturnsAsync(expected);

    ConfigurationDto result = await _handler.HandleAsync(new RotateConfigurationSigningKeyCommand(), _cancellationToken);

    Assert.Same(expected, result);
    Assert.Same(newKey, configuration.SigningKey);
    Assert.Equal(timestamp, configuration.UpdatedOn);

    _configurationRepository.Verify(x => x.SaveAsync(configuration, _cancellationToken), Times.Once);
    _configurationQuerier.Verify(x => x.ReadAsync(configuration, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw InvalidOperationException when the configuration could not be loaded.")]
  public async Task Given_NullConfiguration_When_HandleAsync_Then_InvalidOperationException()
  {
    _configurationRepository.Setup(x => x.LoadAsync(_cancellationToken)).ReturnsAsync((ConfigurationAggregate?)null);

    await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new RotateConfigurationSigningKeyCommand(), _cancellationToken));

    _tokenManager.Verify(x => x.GenerateSigningKey(), Times.Never);
    _configurationRepository.Verify(x => x.SaveAsync(It.IsAny<ConfigurationAggregate>(), It.IsAny<CancellationToken>()), Times.Never);
    _configurationQuerier.Verify(x => x.ReadAsync(It.IsAny<ConfigurationAggregate>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
