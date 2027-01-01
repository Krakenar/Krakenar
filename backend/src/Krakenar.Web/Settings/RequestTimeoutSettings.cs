using FluentValidation;
using Krakenar.Web.Extensions;
using Krakenar.Web.Models.Errors;
using Logitar;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace Krakenar.Web.Settings;

internal sealed record RequestTimeoutSettings
{
  private const string SectionKey = "RequestTimeouts";

  public int DefaultSeconds { get; set; }

  public static RequestTimeoutSettings Initialize(IConfiguration? configuration = null)
  {
    RequestTimeoutSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    settings.DefaultSeconds = EnvironmentHelper.GetInt32("REQUEST_TIMEOUTS_DEFAULT_SECONDS", settings.DefaultSeconds);

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  public void Apply(RequestTimeoutOptions options)
  {
    options.DefaultPolicy = new RequestTimeoutPolicy
    {
      Timeout = TimeSpan.FromSeconds(DefaultSeconds),
      TimeoutStatusCode = StatusCodes.Status504GatewayTimeout,
      WriteTimeoutResponse = WriteTimeoutResponseAsync
    };
  }

  private static async Task WriteTimeoutResponseAsync(HttpContext context)
  {
    ProblemDetailsFactory problemDetailsFactory = context.RequestServices.GetRequiredService<ProblemDetailsFactory>();
    IProblemDetailsService problemDetailsService = context.RequestServices.GetRequiredService<IProblemDetailsService>();

    RequestTimeoutError error = new();
    ProblemDetails problemDetails = problemDetailsFactory.CreateProblemDetails(context, StatusCodes.Status504GatewayTimeout, error);

    context.Response.StatusCode = StatusCodes.Status504GatewayTimeout;
    ProblemDetailsContext problemDetailsContext = new()
    {
      HttpContext = context,
      ProblemDetails = problemDetails
    };
    await problemDetailsService.TryWriteAsync(problemDetailsContext);
  }

  private sealed class Validator : AbstractValidator<RequestTimeoutSettings>
  {
    public Validator()
    {
      RuleFor(x => x.DefaultSeconds).InclusiveBetween(1, 120);
    }
  }
}
