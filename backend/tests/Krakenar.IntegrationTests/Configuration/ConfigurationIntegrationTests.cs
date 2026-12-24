using Krakenar.Contracts;
using Krakenar.Contracts.Configuration;
using Krakenar.Core.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Configuration;

[Trait(Traits.Category, Categories.Integration)]
public class ConfigurationIntegrationTests : IntegrationTests
{
  private readonly IConfigurationService _configurationService;

  public ConfigurationIntegrationTests()
  {
    _configurationService = ServiceProvider.GetRequiredService<IConfigurationService>();
  }

  [Fact(DisplayName = "It should return the unique name and password settings from configuration.")]
  public async Task Given_PlatformConfiguration_When_Read_Then_SettingsReturned()
  {
    Assert.Equal("abcXYZ012-_", Configuration["UniqueNames:AllowedCharacters"]);
    Assert.Equal("10", Configuration["Passwords:RequiredLength"]);
    Assert.Equal("5", Configuration["Passwords:RequiredUniqueChars"]);
    Assert.Equal("False", Configuration["Passwords:RequireNonAlphanumeric"]);
    Assert.Equal("True", Configuration["Passwords:RequireLowercase"]);
    Assert.Equal("True", Configuration["Passwords:RequireUppercase"]);
    Assert.Equal("False", Configuration["Passwords:RequireDigit"]);
    Assert.Equal("PBKDF2", Configuration["Passwords:HashingStrategy"]);

    ConfigurationDto configuration = await _configurationService.ReadAsync();

    Assert.Equal("abcXYZ012-_", configuration.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(10, configuration.PasswordSettings.RequiredLength);
    Assert.Equal(5, configuration.PasswordSettings.RequiredUniqueChars);
    Assert.False(configuration.PasswordSettings.RequireNonAlphanumeric);
    Assert.True(configuration.PasswordSettings.RequireLowercase);
    Assert.True(configuration.PasswordSettings.RequireUppercase);
    Assert.False(configuration.PasswordSettings.RequireDigit);
    Assert.Equal("PBKDF2", configuration.PasswordSettings.HashingStrategy);
  }

  [Fact(DisplayName = "It should return the same configuration when request options are provided.")]
  public async Task Given_RequestOptions_When_Read_Then_SettingsReturned()
  {
    ConfigurationDto withoutOptions = await _configurationService.ReadAsync();
    ConfigurationDto withOptions = await _configurationService.ReadAsync(new RequestOptions());

    Assert.Equal(withoutOptions.UniqueNameSettings.AllowedCharacters, withOptions.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(withoutOptions.PasswordSettings.RequiredLength, withOptions.PasswordSettings.RequiredLength);
    Assert.Equal(withoutOptions.PasswordSettings.RequiredUniqueChars, withOptions.PasswordSettings.RequiredUniqueChars);
    Assert.Equal(withoutOptions.PasswordSettings.RequireNonAlphanumeric, withOptions.PasswordSettings.RequireNonAlphanumeric);
    Assert.Equal(withoutOptions.PasswordSettings.RequireLowercase, withOptions.PasswordSettings.RequireLowercase);
    Assert.Equal(withoutOptions.PasswordSettings.RequireUppercase, withOptions.PasswordSettings.RequireUppercase);
    Assert.Equal(withoutOptions.PasswordSettings.RequireDigit, withOptions.PasswordSettings.RequireDigit);
    Assert.Equal(withoutOptions.PasswordSettings.HashingStrategy, withOptions.PasswordSettings.HashingStrategy);
    Assert.Equal("abcXYZ012-_", withOptions.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(10, withOptions.PasswordSettings.RequiredLength);
  }

  [Fact(DisplayName = "It should return platform configuration when the current realm uses different settings.")]
  public async Task Given_RealmSettings_When_Read_Then_PlatformConfigurationReturned()
  {
    Assert.NotNull(Context.Realm);
    Context.Realm.Update(
      displayName: null,
      description: null,
      url: null,
      uniqueNameSettings: new UniqueNameSettings("abc"),
      passwordSettings: new PasswordSettings(12, 4, false, false, false, false, "ARGON2ID"),
      requireUniqueEmail: null,
      requireConfirmedAccount: null,
      customAttributes: null,
      updatedOn: Context.Timestamp,
      party: Context.Party);
    Assert.Equal("abc", Context.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(12, Context.PasswordSettings.RequiredLength);

    ConfigurationDto configuration = await _configurationService.ReadAsync();

    Assert.Equal("abcXYZ012-_", configuration.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(10, configuration.PasswordSettings.RequiredLength);
    Assert.Equal(5, configuration.PasswordSettings.RequiredUniqueChars);
    Assert.False(configuration.PasswordSettings.RequireNonAlphanumeric);
    Assert.False(configuration.PasswordSettings.RequireDigit);
    Assert.Equal("PBKDF2", configuration.PasswordSettings.HashingStrategy);
    Assert.NotEqual(Context.UniqueNameSettings.AllowedCharacters, configuration.UniqueNameSettings.AllowedCharacters);
    Assert.NotEqual(Context.PasswordSettings.RequiredLength, configuration.PasswordSettings.RequiredLength);
  }

  [Fact(DisplayName = "It should return platform configuration when no realm is selected.")]
  public async Task Given_PlatformContext_When_Read_Then_SettingsReturned()
  {
    Context.Realm = null;
    Context.RealmRowId = null;

    ConfigurationDto configuration = await _configurationService.ReadAsync();

    Assert.Equal("abcXYZ012-_", configuration.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(10, configuration.PasswordSettings.RequiredLength);
    Assert.Equal(5, configuration.PasswordSettings.RequiredUniqueChars);
    Assert.False(configuration.PasswordSettings.RequireNonAlphanumeric);
    Assert.True(configuration.PasswordSettings.RequireLowercase);
    Assert.True(configuration.PasswordSettings.RequireUppercase);
    Assert.False(configuration.PasswordSettings.RequireDigit);
    Assert.Equal("PBKDF2", configuration.PasswordSettings.HashingStrategy);
  }

  [Fact(DisplayName = "It should return the same configuration on consecutive reads.")]
  public async Task Given_InitializedPlatform_When_ReadTwice_Then_SameSettingsReturned()
  {
    ConfigurationDto first = await _configurationService.ReadAsync();
    ConfigurationDto second = await _configurationService.ReadAsync();

    Assert.Equal(first.UniqueNameSettings.AllowedCharacters, second.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(first.PasswordSettings.RequiredLength, second.PasswordSettings.RequiredLength);
    Assert.Equal(first.PasswordSettings.RequiredUniqueChars, second.PasswordSettings.RequiredUniqueChars);
    Assert.Equal(first.PasswordSettings.HashingStrategy, second.PasswordSettings.HashingStrategy);
    Assert.Equal("abcXYZ012-_", first.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(10, first.PasswordSettings.RequiredLength);
  }
}
