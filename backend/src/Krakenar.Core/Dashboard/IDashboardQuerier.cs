using Krakenar.Contracts.Dashboard;

namespace Krakenar.Core.Dashboard;

public interface IDashboardQuerier
{
  Task<StatisticsDto> GetStatisticsAsync(CancellationToken cancellationToken = default);
}
