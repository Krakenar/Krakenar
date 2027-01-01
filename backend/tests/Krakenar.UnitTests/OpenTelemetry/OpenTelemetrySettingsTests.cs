using FluentValidation;
using Microsoft.Extensions.Configuration;

namespace Krakenar.OpenTelemetry;

[Trait(Traits.Category, Categories.Unit)]
[Collection(nameof(OpenTelemetryEnvironmentCollection))]
public class OpenTelemetrySettingsTests
{
  [Fact(DisplayName = "Initialize: it should read ServiceName and OtlpEndpoint from configuration.")]
  public void Given_Configuration_When_Initialize_Then_ValuesBound()
  {
    using EnvironmentVariableScope _ = EnvironmentVariableScope.ClearOpenTelemetry();
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["OpenTelemetry:ServiceName"] = "krakenar-api",
        ["OpenTelemetry:OtlpEndpoint"] = "http://localhost:4317"
      })
      .Build();

    OpenTelemetrySettings settings = OpenTelemetrySettings.Initialize(configuration);

    Assert.Equal("krakenar-api", settings.ServiceName);
    Assert.Equal("http://localhost:4317", settings.OtlpEndpoint);
  }

  [Fact(DisplayName = "Initialize: it should let environment variables override configuration.")]
  public void Given_EnvironmentVariables_When_Initialize_Then_EnvironmentWins()
  {
    using EnvironmentVariableScope _ = EnvironmentVariableScope.SetOpenTelemetry("krakenar-env", "https://otel.example:4318");
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["OpenTelemetry:ServiceName"] = "krakenar-api",
        ["OpenTelemetry:OtlpEndpoint"] = "http://localhost:4317"
      })
      .Build();

    OpenTelemetrySettings settings = OpenTelemetrySettings.Initialize(configuration);

    Assert.Equal("krakenar-env", settings.ServiceName);
    Assert.Equal("https://otel.example:4318", settings.OtlpEndpoint);
  }

  [Fact(DisplayName = "Initialize: it should allow an empty OTLP endpoint.")]
  public void Given_EmptyEndpoint_When_Initialize_Then_SettingsReturned()
  {
    using EnvironmentVariableScope _ = EnvironmentVariableScope.ClearOpenTelemetry();

    OpenTelemetrySettings settings = OpenTelemetrySettings.Initialize();

    Assert.True(string.IsNullOrWhiteSpace(settings.OtlpEndpoint));
  }

  [Fact(DisplayName = "Initialize: it should allow a whitespace OTLP endpoint.")]
  public void Given_WhitespaceEndpoint_When_Initialize_Then_SettingsReturned()
  {
    using EnvironmentVariableScope _ = EnvironmentVariableScope.ClearOpenTelemetry();
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["OpenTelemetry:OtlpEndpoint"] = "   "
      })
      .Build();

    OpenTelemetrySettings settings = OpenTelemetrySettings.Initialize(configuration);

    Assert.Equal("   ", settings.OtlpEndpoint);
  }

  [Fact(DisplayName = "Initialize: it should accept a valid HTTPS OTLP endpoint.")]
  public void Given_HttpsEndpoint_When_Initialize_Then_SettingsReturned()
  {
    using EnvironmentVariableScope _ = EnvironmentVariableScope.ClearOpenTelemetry();
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["OpenTelemetry:ServiceName"] = "krakenar-api",
        ["OpenTelemetry:OtlpEndpoint"] = "https://otel.example:4318"
      })
      .Build();

    OpenTelemetrySettings settings = OpenTelemetrySettings.Initialize(configuration);

    Assert.Equal("https://otel.example:4318", settings.OtlpEndpoint);
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when the service name is whitespace.")]
  public void Given_WhitespaceServiceName_When_Initialize_Then_ValidationException()
  {
    using EnvironmentVariableScope _ = EnvironmentVariableScope.SetOpenTelemetry("   ", "http://localhost:4317");

    Assert.Throws<ValidationException>(() => OpenTelemetrySettings.Initialize());
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when the OTLP endpoint is set without a service name.")]
  public void Given_EndpointWithoutServiceName_When_Initialize_Then_ValidationException()
  {
    using EnvironmentVariableScope _ = EnvironmentVariableScope.SetOpenTelemetry(serviceName: null, otlpEndpoint: "http://localhost:4317");

    Assert.Throws<ValidationException>(() => OpenTelemetrySettings.Initialize());
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when the OTLP endpoint is invalid.")]
  [InlineData("localhost:4317")]
  [InlineData("ftp://localhost:4317")]
  [InlineData("http://")]
  public void Given_InvalidEndpoint_When_Initialize_Then_ValidationException(string endpoint)
  {
    using EnvironmentVariableScope _ = EnvironmentVariableScope.SetOpenTelemetry("krakenar-api", endpoint);

    Assert.Throws<ValidationException>(() => OpenTelemetrySettings.Initialize());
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
