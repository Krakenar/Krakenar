using Krakenar.Contracts;
using Krakenar.Contracts.Dashboard;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Dashboard.Queries;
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
    StatisticsDto expected = new()
    {
      RealmCount = 1,
      UserCount = 2,
      SessionCount = 3,
      MessageCount = 4,
      ContentCount = 5,
      Sessions = [new SessionDto { Id = Guid.NewGuid() }]
    };
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _queryBus.Setup(x => x.ExecuteAsync(It.IsAny<GetDashboardStatisticsQuery>(), cts.Token))
      .ReturnsAsync(expected);

    StatisticsDto result = await _service.GetStatisticsAsync(options.Object);

    Assert.Same(expected, result);
    _queryBus.Verify(x => x.ExecuteAsync(It.IsAny<GetDashboardStatisticsQuery>(), cts.Token), Times.Once);
  }

  [Fact(DisplayName = "GetStatisticsAsync: it should execute the query when options are omitted.")]
  public async Task Given_NoOptions_When_GetStatisticsAsync_Then_QueryExecuted()
  {
    StatisticsDto expected = new();

    _queryBus.Setup(x => x.ExecuteAsync(It.IsAny<GetDashboardStatisticsQuery>(), default))
      .ReturnsAsync(expected);

    StatisticsDto result = await _service.GetStatisticsAsync(options: null);

    Assert.Same(expected, result);
    _queryBus.Verify(x => x.ExecuteAsync(It.IsAny<GetDashboardStatisticsQuery>(), default), Times.Once);
  }

  [Fact(DisplayName = "GetStatisticsAsync: it should use a default cancellation token when options omit one.")]
  public async Task Given_OptionsWithoutToken_When_GetStatisticsAsync_Then_DefaultTokenUsed()
  {
    StatisticsDto expected = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(default(CancellationToken));

    _queryBus.Setup(x => x.ExecuteAsync(It.IsAny<GetDashboardStatisticsQuery>(), default))
      .ReturnsAsync(expected);

    StatisticsDto result = await _service.GetStatisticsAsync(options.Object);

    Assert.Same(expected, result);
    _queryBus.Verify(x => x.ExecuteAsync(It.IsAny<GetDashboardStatisticsQuery>(), default), Times.Once);
  }

  [Fact(DisplayName = "GetStatisticsAsync: it should return empty statistics from the query bus.")]
  public async Task Given_EmptyStatistics_When_GetStatisticsAsync_Then_EmptyReturned()
  {
    StatisticsDto expected = new();

    _queryBus.Setup(x => x.ExecuteAsync(It.IsAny<GetDashboardStatisticsQuery>(), default))
      .ReturnsAsync(expected);

    StatisticsDto result = await _service.GetStatisticsAsync(options: null);

    Assert.Equal(0, result.RealmCount);
    Assert.Equal(0, result.UserCount);
    Assert.Equal(0, result.SessionCount);
    Assert.Equal(0, result.MessageCount);
    Assert.Equal(0, result.ContentCount);
    Assert.Empty(result.Sessions);
  }

  [Fact(DisplayName = "GetStatisticsAsync: it should propagate the query bus exception.")]
  public async Task Given_QueryBusFailure_When_GetStatisticsAsync_Then_ExceptionPropagated()
  {
    InvalidOperationException expected = new("query failed");
    _queryBus.Setup(x => x.ExecuteAsync(It.IsAny<GetDashboardStatisticsQuery>(), default))
      .ThrowsAsync(expected);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _service.GetStatisticsAsync(options: null));

    Assert.Same(expected, exception);
  }

  [Fact(DisplayName = "GetStatisticsAsync: it should propagate cancellation from the query bus.")]
  public async Task Given_CancelledToken_When_GetStatisticsAsync_Then_OperationCanceledException()
  {
    using CancellationTokenSource cts = new();
    cts.Cancel();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _queryBus.Setup(x => x.ExecuteAsync(It.IsAny<GetDashboardStatisticsQuery>(), cts.Token))
      .ThrowsAsync(new OperationCanceledException(cts.Token));

    OperationCanceledException exception = await Assert.ThrowsAsync<OperationCanceledException>(
      () => _service.GetStatisticsAsync(options.Object));

    Assert.Equal(cts.Token, exception.CancellationToken);
    _queryBus.Verify(x => x.ExecuteAsync(It.IsAny<GetDashboardStatisticsQuery>(), cts.Token), Times.Once);
  }
}
