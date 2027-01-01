using Krakenar.Client;
using Krakenar.Web.Extensions;
using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class RateLimitingTests
{
  private static readonly JsonSerializerOptions SerializerOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

  [Fact(DisplayName = "AddKrakenarWeb: it should configure the global API rate limiter.")]
  public void Given_Configuration_When_AddKrakenarWeb_Then_GlobalRateLimiterConfigured()
  {
    IConfiguration configuration = CreateHostConfiguration(enabled: true);
    ServiceCollection services = new();
    services.AddSingleton(configuration);
    services.AddLogging();
    services.AddKrakenarWeb(configuration);

    using ServiceProvider provider = services.BuildServiceProvider();
    RateLimiterOptions options = provider.GetRequiredService<IOptions<RateLimiterOptions>>().Value;

    Assert.Equal(StatusCodes.Status429TooManyRequests, options.RejectionStatusCode);
    Assert.NotNull(options.GlobalLimiter);
    Assert.NotNull(options.OnRejected);
  }

  [Fact(DisplayName = "AddKrakenarWeb: it should skip the global API rate limiter when rate limiting is disabled.")]
  public void Given_DisabledConfiguration_When_AddKrakenarWeb_Then_GlobalRateLimiterSkipped()
  {
    IConfiguration configuration = CreateHostConfiguration(enabled: false);
    ServiceCollection services = new();
    services.AddSingleton(configuration);
    services.AddLogging();
    services.AddKrakenarWeb(configuration);

    using ServiceProvider provider = services.BuildServiceProvider();
    RateLimitingSettings settings = provider.GetRequiredService<RateLimitingSettings>();
    RateLimiterOptions options = provider.GetRequiredService<IOptions<RateLimiterOptions>>().Value;

    Assert.False(settings.Enabled);
    Assert.Null(options.GlobalLimiter);
    Assert.Null(options.OnRejected);
  }

  [Fact(DisplayName = "UseRateLimiter: it should return 429 Problem Details and Retry-After when the Global limit is exceeded.")]
  public async Task Given_ExceededGlobalLimit_When_Request_Then_TooManyRequests()
  {
    await using RateLimitingApplication application = await RateLimitingApplication.StartAsync(enabled: true, globalPermitLimit: 2);
    using HttpClient client = application.CreateClient();

    using HttpResponseMessage first = await client.GetAsync("/api/ping");
    using HttpResponseMessage second = await client.GetAsync("/api/ping");
    using HttpResponseMessage third = await client.GetAsync("/api/ping");

    first.EnsureSuccessStatusCode();
    second.EnsureSuccessStatusCode();
    Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
    Assert.True(third.Headers.RetryAfter?.Delta is not null || !string.IsNullOrWhiteSpace(third.Headers.RetryAfter?.ToString()));

    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(await third.Content.ReadAsStringAsync(), SerializerOptions);
    Assert.NotNull(problemDetails);
    Assert.Equal((int)HttpStatusCode.TooManyRequests, problemDetails.Status);
    Assert.Equal("The request rate limit was exceeded.", problemDetails.Detail);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal("TooManyRequests", problemDetails.Error.Code);
  }

  [Fact(DisplayName = "Authentication: it should reject sign-in attempts when the Authentication policy is exceeded.")]
  public async Task Given_ExceededAuthenticationLimit_When_SignIn_Then_TooManyRequests()
  {
    await using RateLimitingApplication application = await RateLimitingApplication.StartAsync(
      enabled: true,
      globalPermitLimit: 100,
      authenticationPermitLimit: 2);
    using HttpClient client = application.CreateClient();

    using HttpResponseMessage first = await PostSignInAsync(client, "player-one");
    using HttpResponseMessage second = await PostSignInAsync(client, "player-one");
    using HttpResponseMessage third = await PostSignInAsync(client, "player-one");

    first.EnsureSuccessStatusCode();
    second.EnsureSuccessStatusCode();
    Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
  }

  [Fact(DisplayName = "Authentication: it should reject further attempts from the same caller after the Authentication limit.")]
  public async Task Given_ExceededCallerLimit_When_OtherUsernameSignsIn_Then_TooManyRequests()
  {
    await using RateLimitingApplication application = await RateLimitingApplication.StartAsync(
      enabled: true,
      globalPermitLimit: 100,
      authenticationPermitLimit: 1);
    using HttpClient client = application.CreateClient();

    using HttpResponseMessage first = await PostSignInAsync(client, "player-one");
    using HttpResponseMessage other = await PostSignInAsync(client, "player-two");

    first.EnsureSuccessStatusCode();
    Assert.Equal(HttpStatusCode.TooManyRequests, other.StatusCode);
  }

  [Fact(DisplayName = "DisableRateLimiting: it should allow health probes after the API limit is exceeded.")]
  public async Task Given_ExceededLimit_When_Health_Then_Success()
  {
    await using RateLimitingApplication application = await RateLimitingApplication.StartAsync(enabled: true, globalPermitLimit: 1);
    using HttpClient client = application.CreateClient();

    using HttpResponseMessage allowed = await client.GetAsync("/api/ping");
    using HttpResponseMessage limited = await client.GetAsync("/api/ping");
    using HttpResponseMessage health = await client.GetAsync("/health");

    allowed.EnsureSuccessStatusCode();
    Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
    health.EnsureSuccessStatusCode();
    Assert.Equal("Healthy", await health.Content.ReadAsStringAsync());
  }

  [Fact(DisplayName = "UseKrakenarRateLimiting: it should not reject requests when rate limiting is disabled.")]
  public async Task Given_DisabledRateLimiting_When_RequestsExceedPermitLimit_Then_Success()
  {
    await using RateLimitingApplication application = await RateLimitingApplication.StartAsync(enabled: false, globalPermitLimit: 1);
    using HttpClient client = application.CreateClient();

    using HttpResponseMessage first = await client.GetAsync("/api/ping");
    using HttpResponseMessage second = await client.GetAsync("/api/ping");
    using HttpResponseMessage third = await client.GetAsync("/api/ping");

    first.EnsureSuccessStatusCode();
    second.EnsureSuccessStatusCode();
    third.EnsureSuccessStatusCode();
    Assert.Equal("pong", await third.Content.ReadAsStringAsync());
  }

  [Fact(DisplayName = "OnRejected: it should return 429 without recording the password.")]
  public async Task Given_PasswordPayload_When_RateLimited_Then_PasswordIsNotReturned()
  {
    const string password = "SuperSecretPassword1!";
    await using RateLimitingApplication application = await RateLimitingApplication.StartAsync(enabled: true, globalPermitLimit: 1);
    using HttpClient client = application.CreateClient();

    using StringContent payload = new($"{{\"username\":\"admin\",\"password\":\"{password}\"}}", Encoding.UTF8, "application/json");
    using HttpResponseMessage allowed = await client.PostAsync("/api/sign/in", payload);
    using StringContent rejectedPayload = new($"{{\"username\":\"admin\",\"password\":\"{password}\"}}", Encoding.UTF8, "application/json");
    using HttpResponseMessage rejected = await client.PostAsync("/api/sign/in", rejectedPayload);

    allowed.EnsureSuccessStatusCode();
    Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);

    string body = await rejected.Content.ReadAsStringAsync();
    string logs = string.Join(Environment.NewLine, application.Logs);
    Assert.DoesNotContain(password, body, StringComparison.Ordinal);
    Assert.DoesNotContain(password, logs, StringComparison.Ordinal);
  }

  private static async Task<HttpResponseMessage> PostSignInAsync(HttpClient client, string username)
  {
    using StringContent payload = new($"{{\"username\":\"{username}\",\"password\":\"SecretPassword1!\"}}", Encoding.UTF8, "application/json");
    return await client.PostAsync("/api/sign/in", payload);
  }

  private static IConfiguration CreateHostConfiguration(bool enabled)
  {
    Dictionary<string, string?> values = RateLimitingSettingsTests.CreateEnabledValues();
    values["Tokens:SigningKey"] = "0123456789abcdef0123456789abcdef";
    values["ForwardedHeaders:ForwardLimit"] = "1";
    values["Hsts:IsEnabled"] = "true";
    values["Hsts:MaxAge"] = "30.00:00:00";
    values["RateLimiting:Enabled"] = enabled ? "true" : "false";
    values["RequestTimeouts:DefaultSeconds"] = "30";
    return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
  }

  private sealed class RateLimitingApplication : IAsyncDisposable
  {
    private readonly WebApplication _application;
    private readonly CollectingLoggerProvider _loggerProvider;

    public Uri BaseAddress { get; }
    public IReadOnlyList<string> Logs => _loggerProvider.Messages;

    private RateLimitingApplication(WebApplication application, Uri baseAddress, CollectingLoggerProvider loggerProvider)
    {
      _application = application;
      _loggerProvider = loggerProvider;
      BaseAddress = baseAddress;
    }

    public static async Task<RateLimitingApplication> StartAsync(
      bool enabled,
      int globalPermitLimit = 100,
      int authenticationPermitLimit = 10)
    {
      int port = GetFreePort();
      Uri baseAddress = new($"http://127.0.0.1:{port}");
      CollectingLoggerProvider loggerProvider = new();

      Dictionary<string, string?> values = RateLimitingSettingsTests.CreateEnabledValues(
        globalPermitLimit: globalPermitLimit,
        authenticationPermitLimit: authenticationPermitLimit,
        messagingPermitLimit: 100,
        passwordPermitLimit: 100);
      values["RateLimiting:Enabled"] = enabled ? "true" : "false";

      WebApplicationBuilder builder = WebApplication.CreateBuilder();
      builder.WebHost.UseUrls(baseAddress.ToString());
      builder.Configuration.AddInMemoryCollection(values);
      builder.Logging.ClearProviders();
      builder.Logging.AddProvider(loggerProvider);
      RateLimitingSettings settings = RateLimitingSettings.Initialize(builder.Configuration);
      builder.Services.AddSingleton(settings);
      builder.Services.AddSingleton(new AdminSettings());
      builder.Services.AddControllers();
      builder.Services.AddExceptionHandler<ExceptionHandler>();
      builder.Services.AddProblemDetails();
      if (settings.Enabled)
      {
        builder.Services.AddRateLimiter(settings.Apply);
      }

      WebApplication application = builder.Build();
      application.UseExceptionHandler();
      application.UseKrakenarRateLimiting();
      application.MapGet("/api/ping", () => Results.Text("pong")).AllowAnonymous();
      application.MapPost("/api/sign/in", () => Results.Ok()).AllowAnonymous().RequireRateLimiting(RateLimitingPolicies.Authentication);
      application.MapGet("/health", () => Results.Text("Healthy")).AllowAnonymous().DisableRateLimiting();

      await application.StartAsync();
      return new RateLimitingApplication(application, baseAddress, loggerProvider);
    }

    public HttpClient CreateClient() => new()
    {
      BaseAddress = BaseAddress,
      Timeout = TimeSpan.FromSeconds(15)
    };

    public async ValueTask DisposeAsync()
    {
      await _application.StopAsync();
      await _application.DisposeAsync();
    }

    private static int GetFreePort()
    {
      TcpListener listener = new(IPAddress.Loopback, port: 0);
      listener.Start();
      int port = ((IPEndPoint)listener.LocalEndpoint).Port;
      listener.Stop();
      return port;
    }
  }

  private sealed class CollectingLoggerProvider : ILoggerProvider
  {
    public List<string> Messages { get; } = [];

    public ILogger CreateLogger(string categoryName) => new CollectingLogger(Messages);

    public void Dispose()
    {
    }

    private sealed class CollectingLogger : ILogger
    {
      private readonly List<string> _messages;

      public CollectingLogger(List<string> messages)
      {
        _messages = messages;
      }

      public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

      public bool IsEnabled(LogLevel logLevel) => true;

      public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
      {
        lock (_messages)
        {
          _messages.Add(formatter(state, exception));
        }
      }
    }
  }
}
