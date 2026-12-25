using Krakenar.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Krakenar.OpenTelemetry;

public static class DependencyInjectionExtensions
{
  private const string ServiceNamespace = "krakenar";
  private const string HealthPath = "/health";

  public static IServiceCollection AddKrakenarOpenTelemetry(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
  {
    OpenTelemetrySettings settings = OpenTelemetrySettings.Initialize(configuration);
    services.AddSingleton(settings);

    if (string.IsNullOrWhiteSpace(settings.OtlpEndpoint) || string.IsNullOrWhiteSpace(settings.ServiceName))
    {
      return services;
    }
    Uri otlpEndpoint = new(settings.OtlpEndpoint, UriKind.Absolute);

    services.AddOpenTelemetry()
      .ConfigureResource(resource => resource
        .AddService(settings.ServiceName, ServiceNamespace)
        .AddAttributes([new KeyValuePair<string, object>("deployment.environment.name", environment.EnvironmentName.Trim().ToLowerInvariant())]))
      .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation(options =>
        {
          options.Filter = static httpContext => !httpContext.Request.Path.StartsWithSegments(HealthPath);
          options.RecordException = true;
          options.EnrichWithHttpRequest = static (activity, _) => activity.SetTag("url.query", null);
        })
        .AddHttpClientInstrumentation(options =>
        {
          options.RecordException = true;
          options.EnrichWithHttpRequestMessage = static (activity, request) =>
          {
            activity.SetTag("url.query", null);
            if (request.RequestUri is { } uri && !string.IsNullOrEmpty(uri.Query))
            {
              activity.SetTag("url.full", uri.GetLeftPart(UriPartial.Path));
            }
          };
        })
        .AddEntityFrameworkCoreInstrumentation()
        .AddNpgsql()
        .AddSource(KrakenarActivitySource.Name)
        .AddProcessor(new StripSensitiveDatabaseAttributesProcessor())
        .AddOtlpExporter(options => options.Endpoint = otlpEndpoint))
      .WithMetrics(metrics => metrics
        .SetExemplarFilter(ExemplarFilterType.TraceBased)
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddRuntimeInstrumentation()
        .AddProcessInstrumentation()
        .AddMeter("Npgsql")
        .AddOtlpExporter(options => options.Endpoint = otlpEndpoint))
      .WithLogging(
        logging => logging.AddOtlpExporter(options => options.Endpoint = otlpEndpoint),
        options =>
        {
          options.IncludeFormattedMessage = true;
          options.IncludeScopes = true;
        });

    return services;
  }
}
