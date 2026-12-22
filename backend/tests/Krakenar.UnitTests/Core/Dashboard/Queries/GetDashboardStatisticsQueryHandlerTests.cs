using Krakenar.Contracts.Dashboard;
using Moq;

namespace Krakenar.Core.Dashboard.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class GetDashboardStatisticsQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Mock<IDashboardQuerier> _dashboardQuerier = new();
  private readonly GetDashboardStatisticsQueryHandler _handler;

  public GetDashboardStatisticsQueryHandlerTests()
  {
    _handler = new GetDashboardStatisticsQueryHandler(_dashboardQuerier.Object);
  }

  [Fact(DisplayName = "It should return the statistics from the querier.")]
  public async Task Given_Querier_When_HandleAsync_Then_StatisticsReturned()
  {
    StatisticsDto expected = new()
    {
      RealmCount = 3,
      UserCount = 8,
      SessionCount = 5,
      MessageCount = 2,
      ContentCount = 13
    };
    _dashboardQuerier.Setup(x => x.GetStatisticsAsync(_cancellationToken)).ReturnsAsync(expected);

    StatisticsDto result = await _handler.HandleAsync(new GetDashboardStatisticsQuery(), _cancellationToken);

    Assert.Same(expected, result);
    _dashboardQuerier.Verify(x => x.GetStatisticsAsync(_cancellationToken), Times.Once);
  }
}
