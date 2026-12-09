using Krakenar.Contracts;
using Krakenar.Contracts.Configuration;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Configuration.Commands;
using Krakenar.Core.Configuration.Queries;
using Logitar.CQRS;
using Moq;

namespace Krakenar.Core.Configuration;

[Trait(Traits.Category, Categories.Unit)]
public class ConfigurationServiceTests
{
  private readonly Mock<ICommandBus> _commandBus = new();
  private readonly Mock<IQueryBus> _queryBus = new();
  private readonly ConfigurationService _service;

  public ConfigurationServiceTests()
  {
    _service = new ConfigurationService(_commandBus.Object, _queryBus.Object);
  }

  [Fact(DisplayName = "ReadAsync: it should execute ReadConfigurationQuery and forward the cancellation token.")]
  public async Task Given_Options_When_ReadAsync_Then_QueryExecuted()
  {
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    ConfigurationDto expected = new();
    _queryBus.Setup(x => x.ExecuteAsync(It.IsAny<ReadConfigurationQuery>(), cts.Token)).ReturnsAsync(expected);

    ConfigurationDto result = await _service.ReadAsync(options.Object);

    Assert.Same(expected, result);
    _queryBus.Verify(x => x.ExecuteAsync(It.IsAny<ReadConfigurationQuery>(), cts.Token), Times.Once);
  }

  [Fact(DisplayName = "ReplaceAsync: it should execute ReplaceConfigurationCommand with the provided payload.")]
  public async Task Given_Payload_When_ReplaceAsync_Then_CommandExecuted()
  {
    ReplaceConfigurationPayload payload = new()
    {
      UniqueNameSettings = new UniqueNameSettingsDto("abc"),
      PasswordSettings = new PasswordSettingsDto()
    };
    ConfigurationDto expected = new();
    _commandBus.Setup(x => x.ExecuteAsync(It.Is<ReplaceConfigurationCommand>(c => c.Payload == payload), default)).ReturnsAsync(expected);

    ConfigurationDto result = await _service.ReplaceAsync(payload, options: null);

    Assert.Same(expected, result);
    _commandBus.Verify(x => x.ExecuteAsync(It.Is<ReplaceConfigurationCommand>(c => c.Payload == payload), default), Times.Once);
  }

  [Fact(DisplayName = "RotateSigningKeyAsync: it should execute RotateConfigurationSigningKeyCommand.")]
  public async Task Given_Options_When_RotateSigningKeyAsync_Then_CommandExecuted()
  {
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    ConfigurationDto expected = new();
    _commandBus.Setup(x => x.ExecuteAsync(It.IsAny<RotateConfigurationSigningKeyCommand>(), cts.Token)).ReturnsAsync(expected);

    ConfigurationDto result = await _service.RotateSigningKeyAsync(options.Object);

    Assert.Same(expected, result);
    _commandBus.Verify(x => x.ExecuteAsync(It.IsAny<RotateConfigurationSigningKeyCommand>(), cts.Token), Times.Once);
  }

  [Fact(DisplayName = "UpdateAsync: it should execute UpdateConfigurationCommand with the provided payload.")]
  public async Task Given_Payload_When_UpdateAsync_Then_CommandExecuted()
  {
    UpdateConfigurationPayload payload = new() { UniqueNameSettings = new UniqueNameSettingsDto("xyz") };
    ConfigurationDto expected = new();
    _commandBus.Setup(x => x.ExecuteAsync(It.Is<UpdateConfigurationCommand>(c => c.Payload == payload), default)).ReturnsAsync(expected);

    ConfigurationDto result = await _service.UpdateAsync(payload, options: null);

    Assert.Same(expected, result);
    _commandBus.Verify(x => x.ExecuteAsync(It.Is<UpdateConfigurationCommand>(c => c.Payload == payload), default), Times.Once);
  }
}
