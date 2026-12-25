namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class AdminE2ETests : E2ETests
{
  public AdminE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Admin index should return the frontend application.")]
  public async Task Given_Admin_When_Index_Then_SpaReturned()
  {
    await AssertAdminSpaAsync("/admin");
  }

  [Fact(DisplayName = "Admin SPA routes should return the frontend application.")]
  public async Task Given_Admin_When_SpaRoute_Then_SpaReturned()
  {
    await AssertAdminSpaAsync("/admin/users");
  }

  private async Task AssertAdminSpaAsync(string path)
  {
    Uri requestUri = new(path, UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);

    string content = await response.Content.ReadAsStringAsync();
    Assert.Contains("id=\"krakenar\"", content);
    Assert.Contains("window.KRAKENAR_BASE_URL = \"admin\"", content);
    Assert.Contains("window.KRAKENAR_VERSION = \"3.0.0\"", content);
    Assert.Contains("src=\"/assets/index.js\"", content);
    Assert.Contains("href=\"/assets/index.css\"", content);
  }
}
