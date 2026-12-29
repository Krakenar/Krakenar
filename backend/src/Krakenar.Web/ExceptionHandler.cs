using Krakenar.Contracts;
using Krakenar.Web.Extensions;
using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace Krakenar.Web;

internal sealed class ExceptionHandler : IExceptionHandler
{
  private readonly AdminSettings _adminSettings;
  private readonly ILogger<ExceptionHandler> _logger;
  private readonly ProblemDetailsFactory _problemDetailsFactory;
  private readonly IProblemDetailsService _problemDetailsService;

  public ExceptionHandler(
    AdminSettings adminSettings,
    ILogger<ExceptionHandler> logger,
    ProblemDetailsFactory problemDetailsFactory,
    IProblemDetailsService problemDetailsService)
  {
    _adminSettings = adminSettings;
    _logger = logger;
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

    Log(httpContext, exception, statusCode.Value);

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

  private void Log(HttpContext httpContext, Exception exception, int statusCode)
  {
    if (statusCode >= StatusCodes.Status500InternalServerError)
    {
      _logger.LogError(
        exception,
        "An unexpected exception occurred while processing {Method} {Path}.",
        httpContext.Request.Method,
        httpContext.Request.Path.Value);
    }
    else
    {
      _logger.LogWarning(
        exception,
        "A handled exception occurred while processing {Method} {Path}.",
        httpContext.Request.Method,
        httpContext.Request.Path.Value);
    }
  }
}
