using Krakenar.Contracts.Configuration;
using Moq;

namespace Krakenar.Core.Configuration.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class ReadConfigurationQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Mock<IConfigurationQuerier> _configurationQuerier = new();
  private readonly ReadConfigurationQueryHandler _handler;

  public ReadConfigurationQueryHandlerTests()
  {
    _handler = new ReadConfigurationQueryHandler(_configurationQuerier.Object);
  }

  [Fact(DisplayName = "HandleAsync: it should return the configuration from the querier.")]
  public async Task Given_Configuration_When_HandleAsync_Then_Returned()
  {
    ConfigurationDto expected = new();
    _configurationQuerier.Setup(x => x.ReadAsync(_cancellationToken)).ReturnsAsync(expected);

    ConfigurationDto result = await _handler.HandleAsync(new ReadConfigurationQuery(), _cancellationToken);

    Assert.Same(expected, result);
    _configurationQuerier.Verify(x => x.ReadAsync(_cancellationToken), Times.Once);
  }
}
