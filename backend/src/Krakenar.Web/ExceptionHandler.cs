using Krakenar.Contracts;
using Krakenar.Web.Extensions;
using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Options;

namespace Krakenar.Web;

internal sealed class ExceptionHandler : IExceptionHandler
{
  private readonly AdminSettings _adminSettings;
  private readonly ProblemDetailsFactory _problemDetailsFactory;
  private readonly IProblemDetailsService _problemDetailsService;

  public ExceptionHandler(IOptions<AdminSettings> adminSettings, ProblemDetailsFactory problemDetailsFactory, IProblemDetailsService problemDetailsService)
  {
    _adminSettings = adminSettings.Value;
    _problemDetailsFactory = problemDetailsFactory;
    _problemDetailsService = problemDetailsService;
  }

  public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
  {
    int? statusCode = exception.GetStatusCode();
    if (!statusCode.HasValue)
    {
      if (_adminSettings.ExposeErrorDetail)
      {
        statusCode = StatusCodes.Status500InternalServerError;
      }
      else
      {
        return false;
      }
    }

    ErrorDto error = exception.ToError();
    ProblemDetails problemDetails = _problemDetailsFactory.CreateProblemDetails(httpContext, statusCode.Value, error);

    httpContext.Response.StatusCode = statusCode.Value;
    ProblemDetailsContext context = new()
    {
      HttpContext = httpContext,
      ProblemDetails = problemDetails,
      Exception = exception
    };
    return await _problemDetailsService.TryWriteAsync(context);
  }
}
