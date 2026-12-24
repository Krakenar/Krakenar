using Krakenar.Contracts.Dashboard;
using Krakenar.Core.Cqrs;

namespace Krakenar.Core.Dashboard.Queries;

public sealed record GetDashboardStatisticsQuery : IQuery<StatisticsDto>;

internal sealed class GetDashboardStatisticsQueryHandler : IQueryHandler<GetDashboardStatisticsQuery, StatisticsDto>
{
  private readonly IDashboardQuerier _dashboardQuerier;

  public GetDashboardStatisticsQueryHandler(IDashboardQuerier dashboardQuerier)
  {
    _dashboardQuerier = dashboardQuerier;
  }

  public async Task<StatisticsDto> HandleAsync(GetDashboardStatisticsQuery _, CancellationToken cancellationToken)
  {
    return await _dashboardQuerier.GetStatisticsAsync(cancellationToken);
  }
}
