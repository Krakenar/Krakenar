using Krakenar.Contracts;
using Krakenar.Contracts.Dashboard;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Dashboard.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Dashboard;

public class DashboardService : IDashboardService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<IDashboardService, DashboardService>();
    services.AddTransient<IQueryHandler<GetDashboardStatisticsQuery, StatisticsDto>, GetDashboardStatisticsQueryHandler>();
  }

  protected virtual IQueryBus QueryBus { get; }

  public DashboardService(IQueryBus queryBus)
  {
    QueryBus = queryBus;
  }

  public virtual async Task<StatisticsDto> GetStatisticsAsync(IRequestOptions? options)
  {
    GetDashboardStatisticsQuery query = new();
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }
}
