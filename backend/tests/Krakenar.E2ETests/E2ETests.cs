using Krakenar.Client;
using Krakenar.Client.Realms;
using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Microsoft.Extensions.Configuration;

namespace Krakenar;

public abstract class E2ETests : IDisposable
{
  protected virtual IConfiguration Configuration { get; }
  protected virtual KrakenarSettings KrakenarSettings { get; }
  protected virtual HttpClient HttpClient { get; } = new();
  protected virtual RequestOptions RequestOptions { get; } = new();
  protected virtual JsonSerializerOptions SerializerOptions { get; } = new();

  private static readonly SemaphoreSlim RealmInitialization = new(1, 1);

  private RealmDto? _realm = null;
  protected virtual RealmDto Realm => _realm ?? throw new InvalidOperationException("The realm has not been initialized.");

  protected E2ETests()
  {
    Configuration = new ConfigurationBuilder()
      .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
      .AddUserSecrets("3818b49c-60be-4493-b0cd-f436cc8e1aad")
      .Build();
    KrakenarSettings = KrakenarSettings.Initialize(Configuration);

    if (!string.IsNullOrWhiteSpace(KrakenarSettings.BaseUrl))
    {
      HttpClient.BaseAddress = new Uri(KrakenarSettings.BaseUrl.Trim(), UriKind.Absolute);
    }

    SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
  }

  public void Dispose()
  {
    HttpClient.Dispose();
    GC.SuppressFinalize(this);
  }

  protected static void AssertValidationFailures(ErrorDto error, params string[] expected)
  {
    Assert.True(error.Data.TryGetValue("Failures", out object? failures) && failures is not null);

    string serialized = failures is JsonElement element ? element.GetRawText() : JsonSerializer.Serialize(failures);
    foreach (string text in expected)
    {
      Assert.Contains(text, serialized);
    }
  }

  protected virtual async Task InitializeRealmAsync(IRequestOptions? options = null)
  {
    await RealmInitialization.WaitAsync();
    try
    {
      using HttpClient httpClient = new();
      RealmClient realmClient = new(httpClient, KrakenarSettings);

      Guid id = Guid.Parse("86f6c624-d99a-4d43-9298-386cbaee3e91");
      CreateOrReplaceRealmPayload payload = new("e2e-tests")
      {
        DisplayName = "End-to-End Tests",
        RequireUniqueEmail = true,
        RequireConfirmedAccount = true
      };
      CreateOrReplaceRealmResult result = await realmClient.CreateOrReplaceAsync(payload, id, options);
      Assert.NotNull(result.Realm);
      _realm = result.Realm;
    }
    finally
    {
      RealmInitialization.Release();
    }
  }
}
