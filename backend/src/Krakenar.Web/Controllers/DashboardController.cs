using Krakenar.Contracts;
using Krakenar.Contracts.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/dashboard")]
public sealed class DashboardController : ControllerBase
{
  private readonly IDashboardService _dashboardService;

  public DashboardController(IDashboardService dashboardService)
  {
    _dashboardService = dashboardService;
  }

  [HttpGet]
  public async Task<ActionResult<StatisticsDto>> GetAsync(CancellationToken cancellationToken)
  {
    StatisticsDto statistics = await _dashboardService.GetStatisticsAsync(new RequestOptions(cancellationToken));
    return Ok(statistics);
  }
}
