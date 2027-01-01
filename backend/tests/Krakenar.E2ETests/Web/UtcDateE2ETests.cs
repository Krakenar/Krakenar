using System.Text.RegularExpressions;
using Krakenar.Contracts;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class UtcDateE2ETests : E2ETests
{
  private static readonly Regex IsoDateTime = new(
    @"\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d+)?",
    RegexOptions.CultureInvariant | RegexOptions.Compiled);

  public UtcDateE2ETests() : base()
  {
  }

  [Fact(DisplayName = "API responses should serialize dates with a UTC offset.")]
  public async Task Given_AuthenticatedRead_When_RealmReturned_Then_DatesHaveTimeZone()
  {
    await InitializeRealmAsync();

    using HttpResponseMessage response = await SendAuthenticatedAsync(HttpMethod.Get, $"/api/realms/{Realm.Id}");
    string json = await response.Content.ReadAsStringAsync();

    Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    AssertDatesHaveTimeZone(json);
  }

  [Fact(DisplayName = "DateTime field type bounds should round-trip as UTC.")]
  public async Task Given_DateTimeBoundsWithoutOffset_When_CreateFieldType_Then_BoundsAreUtc()
  {
    await InitializeRealmAsync();

    Guid id = Guid.Parse("3f0c9d6a-8b21-4e47-9c5a-1d2e3f4a5b6c");
    string payload = """
      {
        "uniqueName": "UtcWhen",
        "dateTime": {
          "minimumValue": "2020-01-01T00:00:00",
          "maximumValue": "2030-12-31T23:59:59"
        }
      }
      """;

    using HttpResponseMessage created = await SendAuthenticatedJsonAsync(HttpMethod.Put, $"/api/fields/types/{id}", payload, Realm.UniqueSlug);
    string createdJson = await created.Content.ReadAsStringAsync();
    Assert.True(created.IsSuccessStatusCode, createdJson);
    AssertDatesHaveTimeZone(createdJson);
    Assert.Contains("2020-01-01T00:00:00Z", createdJson, StringComparison.Ordinal);
    Assert.Contains("2030-12-31T23:59:59Z", createdJson, StringComparison.Ordinal);

    using HttpResponseMessage read = await SendAuthenticatedAsync(HttpMethod.Get, $"/api/fields/types/{id}", realm: Realm.UniqueSlug);
    string readJson = await read.Content.ReadAsStringAsync();
    Assert.Equal(HttpStatusCode.OK, read.StatusCode);
    AssertDatesHaveTimeZone(readJson);
    Assert.Contains("2020-01-01T00:00:00Z", readJson, StringComparison.Ordinal);
    Assert.Contains("2030-12-31T23:59:59Z", readJson, StringComparison.Ordinal);
  }

  private async Task<HttpResponseMessage> SendAuthenticatedAsync(HttpMethod method, string path, string? realm = null)
  {
    return await SendAuthenticatedJsonAsync(method, path, json: null, realm);
  }

  private async Task<HttpResponseMessage> SendAuthenticatedJsonAsync(HttpMethod method, string path, string? json, string? realm = null)
  {
    Assert.NotNull(KrakenarSettings.Basic);

    Uri requestUri = new(path, UriKind.Relative);
    using HttpRequestMessage request = new(method, requestUri);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, KrakenarSettings.Basic.Encode());
    if (realm is not null)
    {
      Assert.True(request.Headers.TryAddWithoutValidation(Headers.Realm, realm));
    }
    if (json is not null)
    {
      request.Content = new StringContent(json, Encoding.UTF8, "application/json");
    }

    return await HttpClient.SendAsync(request);
  }

  private static void AssertDatesHaveTimeZone(string json)
  {
    MatchCollection matches = IsoDateTime.Matches(json);
    Assert.NotEmpty(matches);

    foreach (Match match in matches)
    {
      int suffixIndex = match.Index + match.Length;
      Assert.True(suffixIndex < json.Length, $"Date '{match.Value}' is missing a time zone.");
      char suffix = json[suffixIndex];
      Assert.True(suffix is 'Z' or '+' or '-', $"Date '{match.Value}' is missing a time zone.");
    }
  }
}
