using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiExplorerSettings(IgnoreApi = true)]
public sealed class AdminController : Controller
{
  public ActionResult Index() => View();
}
