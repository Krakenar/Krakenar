using Krakenar.Client;
using Krakenar.Client.Roles;
using Krakenar.Client.Users;
using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Users;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class UntrustedInputE2ETests : E2ETests
{
  public UntrustedInputE2ETests() : base()
  {
  }

  [Fact(DisplayName = "HTTP search should treat injection payloads as literal terms.")]
  public async Task Given_InjectionPayload_When_SearchRoles_Then_EmptyResults()
  {
    await InitializeRealmAsync();

    KrakenarSettings settings = KrakenarSettings with { Realm = Realm.UniqueSlug };
    using HttpClient httpClient = new();
    RoleClient roles = new(httpClient, settings);

    SearchResults<RoleDto> results = await roles.SearchAsync(new SearchRolesPayload
    {
      Search = new TextSearch(["' OR 1=1 --"], SearchMode.All),
      Limit = 10
    }, RequestOptions);
    Assert.Equal(0, results.Total);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "HTTP search should treat LIKE metacharacters as literal characters.")]
  public async Task Given_LikeMetacharacters_When_SearchRoles_Then_LiteralMatchOnly()
  {
    await InitializeRealmAsync();

    KrakenarSettings settings = KrakenarSettings with { Realm = Realm.UniqueSlug };
    using HttpClient httpClient = new();
    RoleClient roles = new(httpClient, settings);

    string suffix = Guid.NewGuid().ToString("N")[..8];
    RoleDto? percent = null;
    RoleDto? percentDecoy = null;
    RoleDto? underscore = null;
    RoleDto? underscoreDecoy = null;

    try
    {
      percent = (await roles.CreateOrReplaceAsync(new CreateOrReplaceRolePayload($"pct{suffix}")
      {
        DisplayName = "100% Complete"
      }, id: null, RequestOptions)).Role;
      percentDecoy = (await roles.CreateOrReplaceAsync(new CreateOrReplaceRolePayload($"pctx{suffix}")
      {
        DisplayName = "100X Complete"
      }, id: null, RequestOptions)).Role;
      underscore = (await roles.CreateOrReplaceAsync(new CreateOrReplaceRolePayload($"und{suffix}")
      {
        DisplayName = "like_under_score"
      }, id: null, RequestOptions)).Role;
      underscoreDecoy = (await roles.CreateOrReplaceAsync(new CreateOrReplaceRolePayload($"undx{suffix}")
      {
        DisplayName = "likeXunderXscore"
      }, id: null, RequestOptions)).Role;

      SearchResults<RoleDto> percentResults = await roles.SearchAsync(new SearchRolesPayload
      {
        Ids = [percent.Id, percentDecoy.Id],
        Search = new TextSearch(["100%"], SearchMode.All),
        Limit = 10
      }, RequestOptions);
      Assert.Equal(percent.Id, Assert.Single(percentResults.Items).Id);

      SearchResults<RoleDto> underscoreResults = await roles.SearchAsync(new SearchRolesPayload
      {
        Ids = [underscore.Id, underscoreDecoy.Id],
        Search = new TextSearch(["like_under"], SearchMode.All),
        Limit = 10
      }, RequestOptions);
      Assert.Equal(underscore.Id, Assert.Single(underscoreResults.Items).Id);
    }
    finally
    {
      await TryDeleteAsync(roles, percent);
      await TryDeleteAsync(roles, percentDecoy);
      await TryDeleteAsync(roles, underscore);
      await TryDeleteAsync(roles, underscoreDecoy);
    }
  }

  [Theory(DisplayName = "Untrusted picture URLs should return 400 Bad Request.")]
  [InlineData("javascript:alert(1)")]
  [InlineData("ftp://example.com/a.png")]
  [InlineData("file:///etc/passwd")]
  public async Task Given_UntrustedPictureUrl_When_CreateUser_Then_BadRequest(string picture)
  {
    await InitializeRealmAsync();

    KrakenarSettings settings = KrakenarSettings with { Realm = Realm.UniqueSlug };
    using HttpClient httpClient = new();
    UserClient users = new(httpClient, settings);

    string uniqueName = $"url{Guid.NewGuid():N}";
    KrakenarClientException exception = await Assert.ThrowsAsync<KrakenarClientException>(
      () => users.CreateOrReplaceAsync(new CreateOrReplaceUserPayload(uniqueName)
      {
        Picture = picture
      }, id: null, RequestOptions));

    Assert.Equal(HttpStatusCode.BadRequest, exception.Result.StatusCode);
    Assert.NotNull(exception.Result.ProblemDetails);
    Assert.Equal("Validation", exception.Result.ProblemDetails.Error?.Code);
    Assert.Equal("Validation failed.", exception.Result.ProblemDetails.Detail);
    AssertValidationFailures(exception.Result.ProblemDetails.Error!, "Picture");
  }

  private async Task TryDeleteAsync(RoleClient roles, RoleDto? role)
  {
    if (role is not null)
    {
      _ = await roles.DeleteAsync(role.Id, RequestOptions);
    }
  }
}
