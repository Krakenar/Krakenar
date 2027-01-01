using FluentValidation;
using Krakenar.Web.Extensions;
using Krakenar.Web.Models.Errors;
using Krakenar.Web.RateLimiting;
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

  public bool Enabled { get; set; } = true;
  public RateLimitingPolicySettings Global { get; set; } = new();
  public RateLimitingPolicySettings Authentication { get; set; } = new();
  public RateLimitingPolicySettings Messaging { get; set; } = new();
  public RateLimitingPolicySettings Password { get; set; } = new();

  public static RateLimitingSettings Initialize(IConfiguration? configuration = null)
  {
    RateLimitingSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    settings.Enabled = EnvironmentHelper.GetBoolean("RATE_LIMITING_ENABLED", settings.Enabled);
    settings.Global.PermitLimit = EnvironmentHelper.GetInt32("RATE_LIMITING_GLOBAL_PERMIT_LIMIT", settings.Global.PermitLimit);
    settings.Global.Window = EnvironmentHelper.GetInt32("RATE_LIMITING_GLOBAL_WINDOW", settings.Global.Window);
    settings.Authentication.PermitLimit = EnvironmentHelper.GetInt32("RATE_LIMITING_AUTHENTICATION_PERMIT_LIMIT", settings.Authentication.PermitLimit);
    settings.Authentication.Window = EnvironmentHelper.GetInt32("RATE_LIMITING_AUTHENTICATION_WINDOW", settings.Authentication.Window);
    settings.Messaging.PermitLimit = EnvironmentHelper.GetInt32("RATE_LIMITING_MESSAGING_PERMIT_LIMIT", settings.Messaging.PermitLimit);
    settings.Messaging.Window = EnvironmentHelper.GetInt32("RATE_LIMITING_MESSAGING_WINDOW", settings.Messaging.Window);
    settings.Password.PermitLimit = EnvironmentHelper.GetInt32("RATE_LIMITING_PASSWORD_PERMIT_LIMIT", settings.Password.PermitLimit);
    settings.Password.Window = EnvironmentHelper.GetInt32("RATE_LIMITING_PASSWORD_WINDOW", settings.Password.Window);

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  public void Apply(RateLimiterOptions options)
  {
    if (!Enabled)
    {
      return;
    }

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = OnRejectedAsync;
    options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
      PartitionedRateLimiter.Create<HttpContext, string>(GetGlobalPartition),
      PartitionedRateLimiter.Create<HttpContext, string>(GetAuthenticationCallerPartition),
      PartitionedRateLimiter.Create<HttpContext, string>(GetAuthenticationIdentityPartition),
      PartitionedRateLimiter.Create<HttpContext, string>(GetMessagingPartition),
      PartitionedRateLimiter.Create<HttpContext, string>(GetPasswordCallerPartition),
      PartitionedRateLimiter.Create<HttpContext, string>(GetPasswordIdentityPartition));
    options.AddPolicy(RateLimitingPolicies.Authentication, _ => RateLimitPartition.GetNoLimiter(RateLimitingPolicies.Authentication));
    options.AddPolicy(RateLimitingPolicies.Messaging, _ => RateLimitPartition.GetNoLimiter(RateLimitingPolicies.Messaging));
    options.AddPolicy(RateLimitingPolicies.Password, _ => RateLimitPartition.GetNoLimiter(RateLimitingPolicies.Password));
  }

  private RateLimitPartition<string> GetGlobalPartition(HttpContext httpContext)
    => CreateFixedWindowPartition($"global:{GetActorPartitionKey(httpContext)}", Global);

  private RateLimitPartition<string> GetAuthenticationCallerPartition(HttpContext httpContext)
    => HasPolicy(httpContext, RateLimitingPolicies.Authentication)
      ? CreateFixedWindowPartition($"authentication-caller:{GetIpAddressKey(httpContext)}", Authentication)
      : RateLimitPartition.GetNoLimiter("authentication-caller");

  private RateLimitPartition<string> GetAuthenticationIdentityPartition(HttpContext httpContext)
    => HasPolicy(httpContext, RateLimitingPolicies.Authentication)
      ? CreateFixedWindowPartition($"authentication-identity:{RateLimitingTarget.Get(httpContext)}", Authentication)
      : RateLimitPartition.GetNoLimiter("authentication-identity");

  private RateLimitPartition<string> GetMessagingPartition(HttpContext httpContext)
    => HasPolicy(httpContext, RateLimitingPolicies.Messaging)
      ? CreateFixedWindowPartition($"messaging:{GetActorPartitionKey(httpContext)}", Messaging)
      : RateLimitPartition.GetNoLimiter("messaging");

  private RateLimitPartition<string> GetPasswordCallerPartition(HttpContext httpContext)
    => HasPolicy(httpContext, RateLimitingPolicies.Password)
      ? CreateFixedWindowPartition($"password-caller:{GetActorPartitionKey(httpContext)}", Password)
      : RateLimitPartition.GetNoLimiter("password-caller");

  private RateLimitPartition<string> GetPasswordIdentityPartition(HttpContext httpContext)
    => HasPolicy(httpContext, RateLimitingPolicies.Password)
      ? CreateFixedWindowPartition($"password-identity:{RateLimitingTarget.Get(httpContext)}", Password)
      : RateLimitPartition.GetNoLimiter("password-identity");

  private static bool HasPolicy(HttpContext httpContext, string policyName)
    => string.Equals(httpContext.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName, policyName, StringComparison.Ordinal);

  private static RateLimitPartition<string> CreateFixedWindowPartition(string partitionKey, RateLimitingPolicySettings policy)
  {
    return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
    {
      AutoReplenishment = true,
      PermitLimit = policy.PermitLimit,
      QueueLimit = 0,
      Window = TimeSpan.FromSeconds(policy.Window)
    });
  }

  internal static string GetActorPartitionKey(HttpContext httpContext)
  {
    Guid? subjectId = httpContext.GetSubject()?.Id;
    if (subjectId.HasValue)
    {
      return $"subject:{subjectId.Value}";
    }

    Guid? userId = httpContext.GetUser()?.Id;
    if (userId.HasValue)
    {
      return $"principal:{userId.Value}";
    }

    Guid? apiKeyId = httpContext.GetApiKey()?.Id;
    if (apiKeyId.HasValue)
    {
      return $"principal:{apiKeyId.Value}";
    }

    return $"ip:{GetIpAddressKey(httpContext)}";
  }

  internal static string GetIpAddressKey(HttpContext httpContext)
  {
    IPAddress? address = httpContext.Connection.RemoteIpAddress;
    if (address is not null && address.IsIPv4MappedToIPv6)
    {
      address = address.MapToIPv4();
    }

    return address?.ToString() ?? UnknownPartitionKey;
  }

  private static async ValueTask OnRejectedAsync(OnRejectedContext context, CancellationToken cancellationToken)
  {
    HttpContext httpContext = context.HttpContext;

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
      When(x => x.Enabled, () =>
      {
        RuleFor(x => x.Global).SetValidator(new PolicyValidator());
        RuleFor(x => x.Authentication).SetValidator(new PolicyValidator());
        RuleFor(x => x.Messaging).SetValidator(new PolicyValidator());
        RuleFor(x => x.Password).SetValidator(new PolicyValidator());
      });
    }
  }

  private sealed class PolicyValidator : AbstractValidator<RateLimitingPolicySettings>
  {
    public PolicyValidator()
    {
      RuleFor(x => x.PermitLimit).GreaterThan(0);
      RuleFor(x => x.Window).GreaterThan(0);
    }
  }
}
