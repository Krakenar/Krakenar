using Krakenar.Host.Models.Index;
using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Host.Controllers;

[AllowAnonymous]
[ApiController]
[Route("api")]
public class IndexController : ControllerBase
{
  private readonly AdminSettings _adminSettings;

  public IndexController(AdminSettings adminSettings)
  {
    _adminSettings = adminSettings;
  }

  [HttpGet]
  public ActionResult<ApiVersion> Get()
  {
    ApiVersion version = new(_adminSettings.Title, _adminSettings.Version);
    return Ok(version);
  }
}
