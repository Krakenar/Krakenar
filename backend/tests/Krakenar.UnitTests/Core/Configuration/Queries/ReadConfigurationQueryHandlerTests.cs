using Krakenar.Contracts.Configuration;
using Krakenar.Core.Caching;
using Moq;

namespace Krakenar.Core.Configuration.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class ReadConfigurationQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Mock<ICacheService> _cacheService = new();
  private readonly ReadConfigurationQueryHandler _handler;

  public ReadConfigurationQueryHandlerTests()
  {
    _handler = new ReadConfigurationQueryHandler(_cacheService.Object);
  }

  [Fact(DisplayName = "It should return the cached configuration.")]
  public async Task Given_CachedConfiguration_When_HandleAsync_Then_Returned()
  {
    ConfigurationDto expected = new();
    _cacheService.SetupGet(x => x.Configuration).Returns(expected);

    ConfigurationDto result = await _handler.HandleAsync(new ReadConfigurationQuery(), _cancellationToken);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "It should throw InvalidOperationException when the configuration is not in the cache.")]
  public async Task Given_NoCachedConfiguration_When_HandleAsync_Then_InvalidOperationException()
  {
    _cacheService.SetupGet(x => x.Configuration).Returns((ConfigurationDto?)null);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new ReadConfigurationQuery(), _cancellationToken));

    Assert.Equal("The configuration was not found in the cache.", exception.Message);
  }
}
