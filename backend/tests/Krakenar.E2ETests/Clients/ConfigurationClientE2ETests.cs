using Krakenar.Client.Configuration;
using Krakenar.Contracts.Configuration;

namespace Krakenar.Clients;

[Trait(Traits.Category, Categories.EndToEnd)]
public class ConfigurationClientE2ETests : E2ETests
{
  public ConfigurationClientE2ETests() : base()
  {
  }

  [Fact(DisplayName = "It should read the configuration.")]
  public async Task Given_Client_When_ReadAsync_Then_ConfigurationRead()
  {
    using HttpClient httpClient = new();
    ConfigurationClient client = new(httpClient, KrakenarSettings);

    ConfigurationDto configuration = await client.ReadAsync(RequestOptions);
    Assert.False(string.IsNullOrWhiteSpace(configuration.UniqueNameSettings.AllowedCharacters));
    Assert.True(configuration.PasswordSettings.RequiredLength > 0);
    Assert.True(configuration.PasswordSettings.RequiredUniqueChars > 0);
    Assert.False(string.IsNullOrWhiteSpace(configuration.PasswordSettings.HashingStrategy));
  }
}
