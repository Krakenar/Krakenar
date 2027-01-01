using Krakenar.Contracts.Dashboard;
using Krakenar.Contracts.Sessions;
using Moq;

namespace Krakenar.Core.Dashboard.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class GetDashboardStatisticsQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Mock<IDashboardQuerier> _dashboardQuerier = new();
  private readonly GetDashboardStatisticsQueryHandler _handler;

  public GetDashboardStatisticsQueryHandlerTests()
  {
    _cancellationToken = default;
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
      ContentCount = 13,
      Sessions = [new SessionDto { Id = Guid.NewGuid(), IsActive = true }]
    };
    _dashboardQuerier.Setup(x => x.GetStatisticsAsync(_cancellationToken)).ReturnsAsync(expected);

    StatisticsDto result = await _handler.HandleAsync(new GetDashboardStatisticsQuery(), _cancellationToken);

    Assert.Same(expected, result);
    Assert.Equal(3, result.RealmCount);
    Assert.Equal(8, result.UserCount);
    Assert.Equal(5, result.SessionCount);
    Assert.Equal(2, result.MessageCount);
    Assert.Equal(13, result.ContentCount);
    Assert.Single(result.Sessions);
    _dashboardQuerier.Verify(x => x.GetStatisticsAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should return empty statistics when the querier finds no data.")]
  public async Task Given_EmptyStatistics_When_HandleAsync_Then_EmptyReturned()
  {
    StatisticsDto expected = new();
    _dashboardQuerier.Setup(x => x.GetStatisticsAsync(_cancellationToken)).ReturnsAsync(expected);

    StatisticsDto result = await _handler.HandleAsync(new GetDashboardStatisticsQuery(), _cancellationToken);

    Assert.Same(expected, result);
    Assert.Equal(0, result.RealmCount);
    Assert.Equal(0, result.UserCount);
    Assert.Equal(0, result.SessionCount);
    Assert.Equal(0, result.MessageCount);
    Assert.Equal(0, result.ContentCount);
    Assert.Empty(result.Sessions);
  }

  [Fact(DisplayName = "It should forward the cancellation token to the querier.")]
  public async Task Given_CancellationToken_When_HandleAsync_Then_TokenForwarded()
  {
    using CancellationTokenSource cts = new();
    StatisticsDto expected = new() { UserCount = 1 };
    _dashboardQuerier.Setup(x => x.GetStatisticsAsync(cts.Token)).ReturnsAsync(expected);

    StatisticsDto result = await _handler.HandleAsync(new GetDashboardStatisticsQuery(), cts.Token);

    Assert.Same(expected, result);
    _dashboardQuerier.Verify(x => x.GetStatisticsAsync(cts.Token), Times.Once);
    _dashboardQuerier.Verify(x => x.GetStatisticsAsync(default), Times.Never);
  }

  [Fact(DisplayName = "It should query the querier once regardless of the query instance.")]
  public async Task Given_QueryInstance_When_HandleAsync_Then_QuerierCalledOnce()
  {
    StatisticsDto expected = new() { RealmCount = 1 };
    _dashboardQuerier.Setup(x => x.GetStatisticsAsync(_cancellationToken)).ReturnsAsync(expected);

    StatisticsDto first = await _handler.HandleAsync(new GetDashboardStatisticsQuery(), _cancellationToken);
    StatisticsDto second = await _handler.HandleAsync(new GetDashboardStatisticsQuery(), _cancellationToken);

    Assert.Same(expected, first);
    Assert.Same(expected, second);
    _dashboardQuerier.Verify(x => x.GetStatisticsAsync(_cancellationToken), Times.Exactly(2));
  }

  [Fact(DisplayName = "It should propagate the querier exception.")]
  public async Task Given_QuerierFailure_When_HandleAsync_Then_ExceptionPropagated()
  {
    InvalidOperationException expected = new("querier failed");
    _dashboardQuerier.Setup(x => x.GetStatisticsAsync(_cancellationToken)).ThrowsAsync(expected);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new GetDashboardStatisticsQuery(), _cancellationToken));

    Assert.Same(expected, exception);
  }

  [Fact(DisplayName = "It should propagate cancellation from the querier.")]
  public async Task Given_CancelledToken_When_HandleAsync_Then_OperationCanceledException()
  {
    using CancellationTokenSource cts = new();
    cts.Cancel();
    _dashboardQuerier.Setup(x => x.GetStatisticsAsync(cts.Token))
      .ThrowsAsync(new OperationCanceledException(cts.Token));

    OperationCanceledException exception = await Assert.ThrowsAsync<OperationCanceledException>(
      () => _handler.HandleAsync(new GetDashboardStatisticsQuery(), cts.Token));

    Assert.Equal(cts.Token, exception.CancellationToken);
    _dashboardQuerier.Verify(x => x.GetStatisticsAsync(cts.Token), Times.Once);
  }
}
