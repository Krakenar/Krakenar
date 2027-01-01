using Krakenar.Client;
using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class RequestTimeoutTests
{
  private static readonly JsonSerializerOptions SerializerOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

  [Fact(DisplayName = "AddKrakenarWeb: it should configure the default inbound request timeout.")]
  public void Given_Configuration_When_AddKrakenarWeb_Then_DefaultRequestTimeoutConfigured()
  {
    IConfiguration configuration = CreateConfiguration(timeoutSeconds: 7);
    ServiceCollection services = new();
    services.AddSingleton(configuration);
    services.AddLogging();
    services.AddKrakenarWeb(configuration);

    using ServiceProvider provider = services.BuildServiceProvider();
    RequestTimeoutOptions options = provider.GetRequiredService<IOptions<RequestTimeoutOptions>>().Value;

    Assert.NotNull(options.DefaultPolicy);
    Assert.Equal(TimeSpan.FromSeconds(7), options.DefaultPolicy.Timeout);
    Assert.Equal(StatusCodes.Status504GatewayTimeout, options.DefaultPolicy.TimeoutStatusCode);
    Assert.NotNull(options.DefaultPolicy.WriteTimeoutResponse);
  }

  [Fact(DisplayName = "UseRequestTimeouts: it should return 504 Problem Details when a request exceeds the timeout.")]
  public async Task Given_SlowRequest_When_TimeoutExpires_Then_GatewayTimeout()
  {
    await using RequestTimeoutApplication application = await RequestTimeoutApplication.StartAsync(timeoutSeconds: 1);
    using HttpClient client = application.CreateClient();

    long started = Stopwatch.GetTimestamp();
    using HttpResponseMessage response = await client.GetAsync("/slow");
    TimeSpan elapsed = Stopwatch.GetElapsedTime(started);

    Assert.Equal(HttpStatusCode.GatewayTimeout, response.StatusCode);
    Assert.True(elapsed < TimeSpan.FromSeconds(10), $"The slow request timed out after {elapsed}.");

    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(await response.Content.ReadAsStringAsync(), SerializerOptions);
    Assert.NotNull(problemDetails);
    Assert.Equal((int)HttpStatusCode.GatewayTimeout, problemDetails.Status);
    Assert.Equal("The request timed out.", problemDetails.Detail);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal("RequestTimeout", problemDetails.Error.Code);
  }

  [Fact(DisplayName = "DisableRequestTimeout: it should allow a slow endpoint to finish after the default timeout.")]
  public async Task Given_DisabledTimeout_When_SlowRequest_Then_Success()
  {
    await using RequestTimeoutApplication application = await RequestTimeoutApplication.StartAsync(timeoutSeconds: 1);
    using HttpClient client = application.CreateClient();

    using HttpResponseMessage response = await client.GetAsync("/unbounded");

    response.EnsureSuccessStatusCode();
    Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
  }

  private static IConfiguration CreateConfiguration(int timeoutSeconds)
    => new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Tokens:SigningKey"] = "0123456789abcdef0123456789abcdef",
        ["ForwardedHeaders:ForwardLimit"] = "1",
        ["Hsts:IsEnabled"] = "true",
        ["Hsts:MaxAge"] = "30.00:00:00",
        ["RateLimiting:Enabled"] = "true",
        ["RateLimiting:Global:PermitLimit"] = "100",
        ["RateLimiting:Global:Window"] = "1",
        ["RateLimiting:Authentication:PermitLimit"] = "10",
        ["RateLimiting:Authentication:Window"] = "60",
        ["RateLimiting:Messaging:PermitLimit"] = "20",
        ["RateLimiting:Messaging:Window"] = "60",
        ["RateLimiting:Password:PermitLimit"] = "5",
        ["RateLimiting:Password:Window"] = "60",
        ["RequestTimeouts:DefaultSeconds"] = timeoutSeconds.ToString("D", CultureInfo.InvariantCulture)
      })
      .Build();

  private sealed class RequestTimeoutApplication : IAsyncDisposable
  {
    private readonly WebApplication _application;

    public Uri BaseAddress { get; }

    private RequestTimeoutApplication(WebApplication application, Uri baseAddress)
    {
      _application = application;
      BaseAddress = baseAddress;
    }

    public static async Task<RequestTimeoutApplication> StartAsync(int timeoutSeconds)
    {
      int port = GetFreePort();
      Uri baseAddress = new($"http://127.0.0.1:{port}");

      WebApplicationBuilder builder = WebApplication.CreateBuilder();
      builder.WebHost.UseUrls(baseAddress.ToString());
      builder.Configuration.AddConfiguration(CreateConfiguration(timeoutSeconds));
      RequestTimeoutSettings settings = RequestTimeoutSettings.Initialize(builder.Configuration);
      builder.Services.AddSingleton(new AdminSettings());
      builder.Services.AddControllers();
      builder.Services.AddExceptionHandler<ExceptionHandler>();
      builder.Services.AddProblemDetails();
      builder.Services.AddRequestTimeouts(settings.Apply);

      WebApplication application = builder.Build();
      application.UseExceptionHandler();
      application.UseRequestTimeouts();
      application.MapGet("/slow", async (CancellationToken cancellationToken) =>
      {
        await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
        return Results.Ok();
      }).AllowAnonymous();
      application.MapGet("/unbounded", async (CancellationToken cancellationToken) =>
      {
        await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
        return Results.Text("Healthy");
      }).AllowAnonymous().DisableRequestTimeout();

      await application.StartAsync();
      return new RequestTimeoutApplication(application, baseAddress);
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
}
