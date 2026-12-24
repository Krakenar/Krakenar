using Krakenar.Contracts;
using Krakenar.Contracts.Configuration;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Configuration.Queries;
using Krakenar.Core.Cqrs;
using Moq;

namespace Krakenar.Core.Configuration;

[Trait(Traits.Category, Categories.Unit)]
public class ConfigurationServiceTests
{
  private readonly Mock<IQueryBus> _queryBus = new();
  private readonly ConfigurationService _service;

  public ConfigurationServiceTests()
  {
    _service = new ConfigurationService(_queryBus.Object);
  }

  [Fact(DisplayName = "ReadAsync: it should execute ReadConfigurationQuery.")]
  public async Task Given_Options_When_ReadAsync_Then_QueryExecuted()
  {
    ConfigurationDto expected = CreateConfiguration("abc", requiredLength: 12);
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _queryBus.Setup(x => x.ExecuteAsync(It.IsAny<ReadConfigurationQuery>(), cts.Token))
      .ReturnsAsync(expected);

    ConfigurationDto result = await _service.ReadAsync(options.Object);

    Assert.Same(expected, result);
    _queryBus.Verify(x => x.ExecuteAsync(It.IsAny<ReadConfigurationQuery>(), cts.Token), Times.Once);
  }

  [Fact(DisplayName = "ReadAsync: it should execute the query when options are omitted.")]
  public async Task Given_NoOptions_When_ReadAsync_Then_QueryExecuted()
  {
    ConfigurationDto expected = new();

    _queryBus.Setup(x => x.ExecuteAsync(It.IsAny<ReadConfigurationQuery>(), default))
      .ReturnsAsync(expected);

    ConfigurationDto result = await _service.ReadAsync(options: null);

    Assert.Same(expected, result);
    _queryBus.Verify(x => x.ExecuteAsync(It.IsAny<ReadConfigurationQuery>(), default), Times.Once);
  }

  [Fact(DisplayName = "ReadAsync: it should use a default cancellation token when options omit one.")]
  public async Task Given_OptionsWithoutToken_When_ReadAsync_Then_DefaultTokenUsed()
  {
    ConfigurationDto expected = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(default(CancellationToken));

    _queryBus.Setup(x => x.ExecuteAsync(It.IsAny<ReadConfigurationQuery>(), default))
      .ReturnsAsync(expected);

    ConfigurationDto result = await _service.ReadAsync(options.Object);

    Assert.Same(expected, result);
    _queryBus.Verify(x => x.ExecuteAsync(It.IsAny<ReadConfigurationQuery>(), default), Times.Once);
  }

  [Fact(DisplayName = "ReadAsync: it should return the default configuration from the query bus.")]
  public async Task Given_DefaultConfiguration_When_ReadAsync_Then_DefaultsReturned()
  {
    ConfigurationDto expected = new();

    _queryBus.Setup(x => x.ExecuteAsync(It.IsAny<ReadConfigurationQuery>(), default))
      .ReturnsAsync(expected);

    ConfigurationDto result = await _service.ReadAsync(options: null);

    Assert.Equal(new UniqueNameSettingsDto().AllowedCharacters, result.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(8, result.PasswordSettings.RequiredLength);
    Assert.Equal(8, result.PasswordSettings.RequiredUniqueChars);
    Assert.True(result.PasswordSettings.RequireNonAlphanumeric);
    Assert.True(result.PasswordSettings.RequireLowercase);
    Assert.True(result.PasswordSettings.RequireUppercase);
    Assert.True(result.PasswordSettings.RequireDigit);
    Assert.Equal("PBKDF2", result.PasswordSettings.HashingStrategy);
  }

  [Fact(DisplayName = "ReadAsync: it should propagate the query bus exception.")]
  public async Task Given_QueryBusFailure_When_ReadAsync_Then_ExceptionPropagated()
  {
    InvalidOperationException expected = new("query failed");
    _queryBus.Setup(x => x.ExecuteAsync(It.IsAny<ReadConfigurationQuery>(), default))
      .ThrowsAsync(expected);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _service.ReadAsync(options: null));

    Assert.Same(expected, exception);
  }

  [Fact(DisplayName = "ReadAsync: it should propagate cancellation from the query bus.")]
  public async Task Given_CancelledToken_When_ReadAsync_Then_OperationCanceledException()
  {
    using CancellationTokenSource cts = new();
    cts.Cancel();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _queryBus.Setup(x => x.ExecuteAsync(It.IsAny<ReadConfigurationQuery>(), cts.Token))
      .ThrowsAsync(new OperationCanceledException(cts.Token));

    OperationCanceledException exception = await Assert.ThrowsAsync<OperationCanceledException>(
      () => _service.ReadAsync(options.Object));

    Assert.Equal(cts.Token, exception.CancellationToken);
    _queryBus.Verify(x => x.ExecuteAsync(It.IsAny<ReadConfigurationQuery>(), cts.Token), Times.Once);
  }

  private static ConfigurationDto CreateConfiguration(string allowedCharacters, int requiredLength)
  {
    return new ConfigurationDto
    {
      UniqueNameSettings = new UniqueNameSettingsDto(allowedCharacters),
      PasswordSettings = new PasswordSettingsDto(requiredLength, 4, false, true, true, true, "PBKDF2")
    };
  }
}
