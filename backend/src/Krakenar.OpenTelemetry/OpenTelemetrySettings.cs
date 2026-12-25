using FluentValidation;
using Logitar;
using Microsoft.Extensions.Configuration;

namespace Krakenar.OpenTelemetry;

public sealed record OpenTelemetrySettings
{
  private const string SectionKey = "OpenTelemetry";

  public string ServiceName { get; set; } = string.Empty;
  public string? OtlpEndpoint { get; set; }

  public static OpenTelemetrySettings Initialize(IConfiguration? configuration = null)
  {
    OpenTelemetrySettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    settings.ServiceName = EnvironmentHelper.TryGetString("OPEN_TELEMETRY_SERVICE_NAME") ?? settings.ServiceName;
    settings.OtlpEndpoint = EnvironmentHelper.TryGetString("OPEN_TELEMETRY_OTLP_ENDPOINT") ?? settings.OtlpEndpoint;

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  private sealed class Validator : AbstractValidator<OpenTelemetrySettings>
  {
    public Validator()
    {
      When(x => !string.IsNullOrWhiteSpace(x.OtlpEndpoint), () =>
      {
        RuleFor(x => x.ServiceName).NotEmpty();
        RuleFor(x => x.OtlpEndpoint!).Must(BeAValidEndpoint)
          .WithErrorCode("EndpointValidator")
          .WithMessage("The OTLP endpoint must be a valid absolute HTTP or HTTPS URI.");
      });
    }

    private static bool BeAValidEndpoint(string endpoint) => Uri.TryCreate(endpoint, UriKind.Absolute, out Uri? uri)
      && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
      && !string.IsNullOrEmpty(uri.Host);
  }
}
