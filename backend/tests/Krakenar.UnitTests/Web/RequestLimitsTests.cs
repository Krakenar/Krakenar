using FluentValidation;
using Krakenar.Client;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Search;
using Krakenar.Core.Roles.Validators;
using Krakenar.Core.Validation;
using Krakenar.Web.Models.Role;
using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class RequestLimitsTests
{
  private const int TestBodySize = 1024;

  private static readonly JsonSerializerOptions SerializerOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

  [Fact(DisplayName = "AddKrakenarWeb: it should configure the request body size.")]
  public void Given_Configuration_When_AddKrakenarWeb_Then_BodySizeConfigured()
  {
    IConfiguration configuration = CreateConfiguration(TestBodySize);
    ServiceCollection services = new();
    services.AddSingleton(configuration);
    services.AddLogging();
    services.AddKrakenarWeb(configuration);

    using ServiceProvider provider = services.BuildServiceProvider();
    KestrelServerOptions kestrel = provider.GetRequiredService<IOptions<KestrelServerOptions>>().Value;
    IISServerOptions iis = provider.GetRequiredService<IOptions<IISServerOptions>>().Value;
    FormOptions form = provider.GetRequiredService<IOptions<FormOptions>>().Value;
    MvcOptions mvc = provider.GetRequiredService<IOptions<MvcOptions>>().Value;

    Assert.Equal(TestBodySize, kestrel.Limits.MaxRequestBodySize);
    Assert.Equal(TestBodySize, iis.MaxRequestBodySize);
    Assert.Equal(TestBodySize, form.MultipartBodyLengthLimit);
    Assert.Equal(TestBodySize, form.ValueLengthLimit);
    Assert.Contains(mvc.Filters, filter => filter is RequestSizeLimitAttribute);
  }

  [Fact(DisplayName = "BodySize: it should return 413 or 400 when the request body is oversized.")]
  public async Task Given_OversizedBody_When_Post_Then_PayloadRejected()
  {
    await using RequestLimitsApplication application = await RequestLimitsApplication.StartAsync(TestBodySize);
    using HttpClient client = application.CreateClient();

    using ByteArrayContent content = new(new byte[TestBodySize + 1]);
    content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
    using HttpResponseMessage response = await client.PostAsync("/payload", content);

    Assert.True(
      response.StatusCode is HttpStatusCode.RequestEntityTooLarge or HttpStatusCode.BadRequest,
      $"Expected 413 or 400, received {(int)response.StatusCode}.");
  }

  [Fact(DisplayName = "BodySize: it should accept a request body at the configured limit.")]
  public async Task Given_BodyAtLimit_When_Post_Then_Success()
  {
    await using RequestLimitsApplication application = await RequestLimitsApplication.StartAsync(TestBodySize);
    using HttpClient client = application.CreateClient();

    using ByteArrayContent content = new(new byte[TestBodySize]);
    content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
    using HttpResponseMessage response = await client.PostAsync("/payload", content);

    response.EnsureSuccessStatusCode();
    Assert.Equal("Accepted", await response.Content.ReadAsStringAsync());
  }

  [Fact(DisplayName = "Search pagination: it should accept the maximum limit over HTTP.")]
  public async Task Given_MaximumLimit_When_Search_Then_Success()
  {
    await using RequestLimitsApplication application = await RequestLimitsApplication.StartAsync(TestBodySize);
    using HttpClient client = application.CreateClient();

    using HttpResponseMessage response = await client.GetAsync($"/api/roles?limit={SearchValidator<RoleSort>.MaximumLimit}");

    response.EnsureSuccessStatusCode();
  }

  [Fact(DisplayName = "Search pagination: it should return 400 when the limit exceeds the maximum over HTTP.")]
  public async Task Given_LimitOverMaximum_When_Search_Then_BadRequest()
  {
    await using RequestLimitsApplication application = await RequestLimitsApplication.StartAsync(TestBodySize);
    using HttpClient client = application.CreateClient();

    using HttpResponseMessage response = await client.GetAsync($"/api/roles?limit={SearchValidator<RoleSort>.MaximumLimit + 1}");

    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

    Krakenar.Client.ProblemDetails? problemDetails = JsonSerializer.Deserialize<Krakenar.Client.ProblemDetails>(await response.Content.ReadAsStringAsync(), SerializerOptions);
    Assert.NotNull(problemDetails);
    Assert.Equal((int)HttpStatusCode.BadRequest, problemDetails.Status);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal("Validation", problemDetails.Error.Code);
  }

  private static IConfiguration CreateConfiguration(int bodySize)
    => new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Tokens:SigningKey"] = "0123456789abcdef0123456789abcdef",
        ["ForwardedHeaders:ForwardLimit"] = "1",
        ["Hsts:IsEnabled"] = "true",
        ["Hsts:MaxAge"] = "30.00:00:00",
        ["RequestLimits:BodySize"] = bodySize.ToString("D", CultureInfo.InvariantCulture),
        ["RequestTimeouts:DefaultSeconds"] = "30"
      })
      .Build();

  private sealed class RequestLimitsApplication : IAsyncDisposable
  {
    private readonly WebApplication _application;

    public Uri BaseAddress { get; }

    private RequestLimitsApplication(WebApplication application, Uri baseAddress)
    {
      _application = application;
      BaseAddress = baseAddress;
    }

    public static async Task<RequestLimitsApplication> StartAsync(int bodySize)
    {
      int port = GetFreePort();
      Uri baseAddress = new($"http://127.0.0.1:{port}");

      WebApplicationBuilder builder = WebApplication.CreateBuilder();
      builder.WebHost.UseUrls(baseAddress.ToString());
      builder.Configuration.AddConfiguration(CreateConfiguration(bodySize));
      RequestLimitSettings settings = RequestLimitSettings.Initialize(builder.Configuration);
      builder.Services.AddSingleton(new AdminSettings());
      builder.Services.AddLogging();
      builder.Services.Configure<KestrelServerOptions>(settings.Apply);
      builder.Services.Configure<IISServerOptions>(settings.Apply);
      builder.Services.Configure<FormOptions>(settings.Apply);
      builder.Services.AddControllers(settings.Apply);
      builder.Services.AddExceptionHandler<ExceptionHandler>();
      builder.Services.AddProblemDetails();

      WebApplication application = builder.Build();
      application.UseExceptionHandler();
      application.MapGet("/api/roles", (int? limit) =>
      {
        SearchRolesParameters parameters = new() { Limit = limit };
        SearchRolesPayload payload = parameters.ToPayload();
        new SearchRolesValidator().ValidateAndThrow(payload);
        return Results.Ok();
      });
      application.MapPost("/payload", async (HttpRequest request) =>
      {
        using MemoryStream buffer = new();
        await request.Body.CopyToAsync(buffer);
        return Results.Text("Accepted");
      });

      await application.StartAsync();
      return new RequestLimitsApplication(application, baseAddress);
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
