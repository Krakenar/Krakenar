using FluentValidation;
using Krakenar.Web.Extensions;
using Krakenar.Web.Models.Errors;
using Logitar;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.RateLimiting;
using System.Globalization;
using System.Threading.RateLimiting;

namespace Krakenar.Web.Settings;

internal sealed record RateLimitingSettings
{
  private const string SectionKey = "RateLimiting";
  private const string UnknownPartitionKey = "unknown";

  public int PermitLimit { get; set; }
  public int WindowSeconds { get; set; }

  public static RateLimitingSettings Initialize(IConfiguration? configuration = null)
  {
    RateLimitingSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    settings.PermitLimit = EnvironmentHelper.GetInt32("RATE_LIMIT_PERMIT_LIMIT", settings.PermitLimit);
    settings.WindowSeconds = EnvironmentHelper.GetInt32("RATE_LIMIT_WINDOW_SECONDS", settings.WindowSeconds);

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  public void Apply(RateLimiterOptions options)
  {
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = OnRejectedAsync;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(GetPartition);
  }

  private RateLimitPartition<string> GetPartition(HttpContext httpContext)
  {
    string partitionKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? UnknownPartitionKey;
    return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
    {
      AutoReplenishment = true,
      PermitLimit = PermitLimit,
      QueueLimit = 0,
      Window = TimeSpan.FromSeconds(WindowSeconds)
    });
  }

  private static async ValueTask OnRejectedAsync(OnRejectedContext context, CancellationToken cancellationToken)
  {
    HttpContext httpContext = context.HttpContext;
    ILogger logger = httpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger<RateLimitingSettings>();
    logger.LogWarning(
      "Rate limit exceeded while processing {Method} {Path} from {RemoteIpAddress}.",
      httpContext.Request.Method,
      httpContext.Request.Path.Value,
      httpContext.Connection.RemoteIpAddress);

    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
    {
      int retryAfterSeconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
      httpContext.Response.Headers.RetryAfter = retryAfterSeconds.ToString(CultureInfo.InvariantCulture);
    }

    ProblemDetailsFactory problemDetailsFactory = httpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
    IProblemDetailsService problemDetailsService = httpContext.RequestServices.GetRequiredService<IProblemDetailsService>();

    TooManyRequestsError error = new();
    ProblemDetails problemDetails = problemDetailsFactory.CreateProblemDetails(httpContext, StatusCodes.Status429TooManyRequests, error);

    httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
    ProblemDetailsContext problemDetailsContext = new()
    {
      HttpContext = httpContext,
      ProblemDetails = problemDetails
    };
    cancellationToken.ThrowIfCancellationRequested();
    await problemDetailsService.TryWriteAsync(problemDetailsContext);
  }

  private sealed class Validator : AbstractValidator<RateLimitingSettings>
  {
    public Validator()
    {
      RuleFor(x => x.PermitLimit).InclusiveBetween(1, 10000);
      RuleFor(x => x.WindowSeconds).InclusiveBetween(1, 3600);
    }
  }
}
