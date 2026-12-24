using Krakenar.Contracts;
using Krakenar.Contracts.Dashboard;

namespace Krakenar.Client.Dashboard;

internal sealed class DashboardClient : KrakenarClient, IDashboardService
{
  public DashboardClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public async Task<StatisticsDto> GetStatisticsAsync(IRequestOptions? options)
  {
    return (await GetAsync<StatisticsDto>(new Uri("/api/dashboard", UriKind.Relative), options)).GetValue();
  }
}
