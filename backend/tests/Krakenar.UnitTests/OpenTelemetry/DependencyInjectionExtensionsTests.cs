using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Krakenar.OpenTelemetry;

[Trait(Traits.Category, Categories.Unit)]
[Collection(nameof(OpenTelemetryEnvironmentCollection))]
public class DependencyInjectionExtensionsTests
{
  [Fact(DisplayName = "AddKrakenarOpenTelemetry: it should register settings and skip the SDK when the OTLP endpoint is empty.")]
  public void Given_EmptyEndpoint_When_AddKrakenarOpenTelemetry_Then_SettingsRegistered()
  {
    using EnvironmentVariableScope _ = EnvironmentVariableScope.ClearOpenTelemetry();
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["OpenTelemetry:ServiceName"] = "krakenar-api"
      })
      .Build();
    ServiceCollection services = new();

    IServiceCollection result = services.AddKrakenarOpenTelemetry(configuration, CreateEnvironment());

    Assert.Same(services, result);
    using ServiceProvider provider = services.BuildServiceProvider();
    OpenTelemetrySettings settings = provider.GetRequiredService<OpenTelemetrySettings>();
    Assert.Equal("krakenar-api", settings.ServiceName);
    Assert.True(string.IsNullOrWhiteSpace(settings.OtlpEndpoint));
    Assert.Null(provider.GetService<TracerProvider>());
    Assert.Null(provider.GetService<MeterProvider>());
  }

  [Fact(DisplayName = "AddKrakenarOpenTelemetry: it should skip the SDK when the OTLP endpoint is whitespace.")]
  public void Given_WhitespaceEndpoint_When_AddKrakenarOpenTelemetry_Then_SdkSkipped()
  {
    using EnvironmentVariableScope _ = EnvironmentVariableScope.ClearOpenTelemetry();
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["OpenTelemetry:OtlpEndpoint"] = "   "
      })
      .Build();
    ServiceCollection services = new();

    services.AddKrakenarOpenTelemetry(configuration, CreateEnvironment());

    using ServiceProvider provider = services.BuildServiceProvider();
    Assert.Null(provider.GetService<TracerProvider>());
    Assert.Null(provider.GetService<MeterProvider>());
  }

  [Fact(DisplayName = "AddKrakenarOpenTelemetry: it should configure the SDK when the OTLP endpoint is set.")]
  public void Given_OtlpEndpoint_When_AddKrakenarOpenTelemetry_Then_SdkConfigured()
  {
    using EnvironmentVariableScope _ = EnvironmentVariableScope.SetOpenTelemetry("krakenar-api", "http://localhost:4317");
    ServiceCollection services = new();
    services.AddLogging();

    services.AddKrakenarOpenTelemetry(new ConfigurationBuilder().Build(), CreateEnvironment());

    using ServiceProvider provider = services.BuildServiceProvider();
    OpenTelemetrySettings settings = provider.GetRequiredService<OpenTelemetrySettings>();
    Assert.Equal("krakenar-api", settings.ServiceName);
    Assert.Equal("http://localhost:4317", settings.OtlpEndpoint);
    Assert.NotNull(provider.GetService<TracerProvider>());
    Assert.NotNull(provider.GetService<MeterProvider>());
  }

  private static IHostEnvironment CreateEnvironment()
  {
    Mock<IHostEnvironment> environment = new();
    environment.SetupGet(x => x.EnvironmentName).Returns("Development");
    return environment.Object;
  }

  private sealed class EnvironmentVariableScope : IDisposable
  {
    private readonly string? _serviceName;
    private readonly string? _otlpEndpoint;

    private EnvironmentVariableScope()
    {
      _serviceName = Environment.GetEnvironmentVariable("OPEN_TELEMETRY_SERVICE_NAME");
      _otlpEndpoint = Environment.GetEnvironmentVariable("OPEN_TELEMETRY_OTLP_ENDPOINT");
    }

    public static EnvironmentVariableScope ClearOpenTelemetry()
    {
      EnvironmentVariableScope scope = new();
      Environment.SetEnvironmentVariable("OPEN_TELEMETRY_SERVICE_NAME", null);
      Environment.SetEnvironmentVariable("OPEN_TELEMETRY_OTLP_ENDPOINT", null);
      return scope;
    }

    public static EnvironmentVariableScope SetOpenTelemetry(string? serviceName, string? otlpEndpoint)
    {
      EnvironmentVariableScope scope = ClearOpenTelemetry();
      Environment.SetEnvironmentVariable("OPEN_TELEMETRY_SERVICE_NAME", serviceName);
      Environment.SetEnvironmentVariable("OPEN_TELEMETRY_OTLP_ENDPOINT", otlpEndpoint);
      return scope;
    }

    public void Dispose()
    {
      Environment.SetEnvironmentVariable("OPEN_TELEMETRY_SERVICE_NAME", _serviceName);
      Environment.SetEnvironmentVariable("OPEN_TELEMETRY_OTLP_ENDPOINT", _otlpEndpoint);
      GC.SuppressFinalize(this);
    }
  }
}
