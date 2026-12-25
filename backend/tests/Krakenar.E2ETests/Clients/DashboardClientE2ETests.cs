using Krakenar.Client.Dashboard;
using Krakenar.Contracts.Dashboard;

namespace Krakenar.Clients;

[Trait(Traits.Category, Categories.EndToEnd)]
public class DashboardClientE2ETests : E2ETests
{
  public DashboardClientE2ETests() : base()
  {
  }

  [Fact(DisplayName = "It should read the dashboard statistics.")]
  public async Task Given_Realm_When_GetStatisticsAsync_Then_StatisticsRead()
  {
    await InitializeRealmAsync();

    using HttpClient httpClient = new();
    KrakenarSettings.Realm = Realm.UniqueSlug;
    DashboardClient client = new(httpClient, KrakenarSettings);

    StatisticsDto statistics = await client.GetStatisticsAsync(RequestOptions);
    Assert.True(statistics.RealmCount >= 1);
    Assert.True(statistics.UserCount >= 0);
    Assert.True(statistics.SessionCount >= 0);
    Assert.True(statistics.MessageCount >= 0);
    Assert.True(statistics.ContentCount >= 0);
    Assert.NotNull(statistics.Sessions);
  }
}
