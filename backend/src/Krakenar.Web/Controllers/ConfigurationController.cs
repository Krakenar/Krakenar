using Krakenar.Contracts;
using Krakenar.Contracts.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/configuration")]
public sealed class ConfigurationController : ControllerBase
{
  private readonly IConfigurationService _configurationService;

  public ConfigurationController(IConfigurationService configurationService)
  {
    _configurationService = configurationService;
  }

  [HttpGet]
  public async Task<ActionResult<ConfigurationDto>> ReadAsync(CancellationToken cancellationToken)
  {
    ConfigurationDto configuration = await _configurationService.ReadAsync(new RequestOptions(cancellationToken));
    return Ok(configuration);
  }
}
