using Krakenar.Contracts;
using Krakenar.Contracts.Dashboard;
using Krakenar.Core.Dashboard.Queries;
using Logitar.CQRS;
using Moq;

namespace Krakenar.Core.Dashboard;

[Trait(Traits.Category, Categories.Unit)]
public class DashboardServiceTests
{
  private readonly Mock<IQueryBus> _queryBus = new();
  private readonly DashboardService _service;

  public DashboardServiceTests()
  {
    _service = new DashboardService(_queryBus.Object);
  }

  [Fact(DisplayName = "GetStatisticsAsync: it should execute GetDashboardStatisticsQuery.")]
  public async Task Given_Options_When_GetStatisticsAsync_Then_QueryExecuted()
  {
    StatisticsDto expected = new() { RealmCount = 1, UserCount = 2 };
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _queryBus.Setup(x => x.ExecuteAsync(It.IsAny<GetDashboardStatisticsQuery>(), cts.Token))
      .ReturnsAsync(expected);

    StatisticsDto result = await _service.GetStatisticsAsync(options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "GetStatisticsAsync: it should execute the query when options are omitted.")]
  public async Task Given_NoOptions_When_GetStatisticsAsync_Then_QueryExecuted()
  {
    StatisticsDto expected = new();

    _queryBus.Setup(x => x.ExecuteAsync(It.IsAny<GetDashboardStatisticsQuery>(), default))
      .ReturnsAsync(expected);

    StatisticsDto result = await _service.GetStatisticsAsync(options: null);

    Assert.Same(expected, result);
  }
}
