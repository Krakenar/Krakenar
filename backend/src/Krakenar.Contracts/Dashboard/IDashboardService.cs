namespace Krakenar.Contracts.Dashboard;

public interface IDashboardService
{
  Task<StatisticsDto> GetStatisticsAsync(IRequestOptions? options = null);
}
