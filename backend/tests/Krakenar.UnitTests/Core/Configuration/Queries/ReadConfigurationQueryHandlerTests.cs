using Bogus;
using Krakenar.Contracts.Configuration;
using Krakenar.Core.Passwords;
using Krakenar.Core.Settings;

namespace Krakenar.Core.Configuration.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class ReadConfigurationQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  public ReadConfigurationQueryHandlerTests()
  {
    _cancellationToken = default;
  }

  [Fact(DisplayName = "It should return the unique name and password settings from configuration.")]
  public async Task Given_ConfiguredSettings_When_HandleAsync_Then_ConfigurationReturned()
  {
    UniqueNameSettings uniqueNameSettings = new(_faker.Random.String2(10, "abcXYZ012-_"));
    PasswordSettings passwordSettings = new(12, 6, false, true, false, true, "ARGON2ID");
    ReadConfigurationQueryHandler handler = new(passwordSettings, uniqueNameSettings);

    ConfigurationDto configuration = await handler.HandleAsync(new ReadConfigurationQuery(), _cancellationToken);

    Assert.Equal(uniqueNameSettings.AllowedCharacters, configuration.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(passwordSettings.RequiredLength, configuration.PasswordSettings.RequiredLength);
    Assert.Equal(passwordSettings.RequiredUniqueChars, configuration.PasswordSettings.RequiredUniqueChars);
    Assert.Equal(passwordSettings.RequireNonAlphanumeric, configuration.PasswordSettings.RequireNonAlphanumeric);
    Assert.Equal(passwordSettings.RequireLowercase, configuration.PasswordSettings.RequireLowercase);
    Assert.Equal(passwordSettings.RequireUppercase, configuration.PasswordSettings.RequireUppercase);
    Assert.Equal(passwordSettings.RequireDigit, configuration.PasswordSettings.RequireDigit);
    Assert.Equal(passwordSettings.HashingStrategy, configuration.PasswordSettings.HashingStrategy);
  }

  [Fact(DisplayName = "It should map configuration into new DTO instances.")]
  public async Task Given_ConfiguredSettings_When_HandleAsync_Then_NewDtosReturned()
  {
    UniqueNameSettings uniqueNameSettings = new("abcXYZ012");
    PasswordSettings passwordSettings = new(12, 6, false, true, false, true, "ARGON2ID");
    ReadConfigurationQueryHandler handler = new(passwordSettings, uniqueNameSettings);

    ConfigurationDto first = await handler.HandleAsync(new ReadConfigurationQuery(), _cancellationToken);
    ConfigurationDto second = await handler.HandleAsync(new ReadConfigurationQuery(), _cancellationToken);

    Assert.NotSame(first, second);
    Assert.NotSame(first.UniqueNameSettings, second.UniqueNameSettings);
    Assert.NotSame(first.PasswordSettings, second.PasswordSettings);
    Assert.Equal(first.UniqueNameSettings.AllowedCharacters, second.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(first.PasswordSettings.RequiredLength, second.PasswordSettings.RequiredLength);
  }

  [Fact(DisplayName = "It should return the default unique name and password settings.")]
  public async Task Given_DefaultSettings_When_HandleAsync_Then_DefaultsReturned()
  {
    UniqueNameSettings uniqueNameSettings = new();
    PasswordSettings passwordSettings = new();
    ReadConfigurationQueryHandler handler = new(passwordSettings, uniqueNameSettings);

    ConfigurationDto configuration = await handler.HandleAsync(new ReadConfigurationQuery(), _cancellationToken);

    Assert.Equal(uniqueNameSettings.AllowedCharacters, configuration.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(8, configuration.PasswordSettings.RequiredLength);
    Assert.Equal(8, configuration.PasswordSettings.RequiredUniqueChars);
    Assert.True(configuration.PasswordSettings.RequireNonAlphanumeric);
    Assert.True(configuration.PasswordSettings.RequireLowercase);
    Assert.True(configuration.PasswordSettings.RequireUppercase);
    Assert.True(configuration.PasswordSettings.RequireDigit);
    Assert.Equal("PBKDF2", configuration.PasswordSettings.HashingStrategy);
  }

  [Fact(DisplayName = "It should return a null allowed-character set when unique names allow every character.")]
  public async Task Given_NullAllowedCharacters_When_HandleAsync_Then_NullReturned()
  {
    UniqueNameSettings uniqueNameSettings = new(allowedCharacters: null);
    PasswordSettings passwordSettings = new();
    ReadConfigurationQueryHandler handler = new(passwordSettings, uniqueNameSettings);

    ConfigurationDto configuration = await handler.HandleAsync(new ReadConfigurationQuery(), _cancellationToken);

    Assert.Null(configuration.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(passwordSettings.HashingStrategy, configuration.PasswordSettings.HashingStrategy);
  }

  [Fact(DisplayName = "It should return the minimum password length when complexity flags are disabled.")]
  public async Task Given_MinimumPasswordLength_When_HandleAsync_Then_BoundaryValuesReturned()
  {
    UniqueNameSettings uniqueNameSettings = new("a");
    PasswordSettings passwordSettings = new(1, 1, false, false, false, false, "PBKDF2");
    ReadConfigurationQueryHandler handler = new(passwordSettings, uniqueNameSettings);

    ConfigurationDto configuration = await handler.HandleAsync(new ReadConfigurationQuery(), _cancellationToken);

    Assert.Equal("a", configuration.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(1, configuration.PasswordSettings.RequiredLength);
    Assert.Equal(1, configuration.PasswordSettings.RequiredUniqueChars);
    Assert.False(configuration.PasswordSettings.RequireNonAlphanumeric);
    Assert.False(configuration.PasswordSettings.RequireLowercase);
    Assert.False(configuration.PasswordSettings.RequireUppercase);
    Assert.False(configuration.PasswordSettings.RequireDigit);
  }

  [Fact(DisplayName = "It should return the maximum allowed-character length.")]
  public async Task Given_MaximumAllowedCharacters_When_HandleAsync_Then_BoundaryValueReturned()
  {
    string allowedCharacters = new('a', byte.MaxValue);
    UniqueNameSettings uniqueNameSettings = new(allowedCharacters);
    PasswordSettings passwordSettings = new(Password.MaximumLength, Password.MaximumLength, true, true, true, true, new string('P', byte.MaxValue));
    ReadConfigurationQueryHandler handler = new(passwordSettings, uniqueNameSettings);

    ConfigurationDto configuration = await handler.HandleAsync(new ReadConfigurationQuery(), _cancellationToken);

    Assert.Equal(allowedCharacters, configuration.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(Password.MaximumLength, configuration.PasswordSettings.RequiredLength);
    Assert.Equal(Password.MaximumLength, configuration.PasswordSettings.RequiredUniqueChars);
    Assert.Equal(byte.MaxValue, configuration.PasswordSettings.HashingStrategy.Length);
  }

  [Fact(DisplayName = "It should throw when the cancellation token is already cancelled.")]
  public async Task Given_CancelledToken_When_HandleAsync_Then_OperationCanceledException()
  {
    using CancellationTokenSource cts = new();
    cts.Cancel();
    ReadConfigurationQueryHandler handler = new(new PasswordSettings(), new UniqueNameSettings());

    OperationCanceledException exception = await Assert.ThrowsAsync<OperationCanceledException>(
      () => handler.HandleAsync(new ReadConfigurationQuery(), cts.Token));

    Assert.Equal(cts.Token, exception.CancellationToken);
  }

  [Fact(DisplayName = "It should throw when password settings are missing.")]
  public async Task Given_MissingPasswordSettings_When_HandleAsync_Then_NullReferenceException()
  {
    ReadConfigurationQueryHandler handler = new(passwordSettings: null!, new UniqueNameSettings());

    await Assert.ThrowsAsync<NullReferenceException>(
      () => handler.HandleAsync(new ReadConfigurationQuery(), _cancellationToken));
  }

  [Fact(DisplayName = "It should throw when unique name settings are missing.")]
  public async Task Given_MissingUniqueNameSettings_When_HandleAsync_Then_NullReferenceException()
  {
    ReadConfigurationQueryHandler handler = new(new PasswordSettings(), uniqueNameSettings: null!);

    await Assert.ThrowsAsync<NullReferenceException>(
      () => handler.HandleAsync(new ReadConfigurationQuery(), _cancellationToken));
  }
}
