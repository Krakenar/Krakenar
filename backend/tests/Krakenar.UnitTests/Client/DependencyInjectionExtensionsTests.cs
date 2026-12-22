using FluentValidation;
using Krakenar.Contracts.Realms;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Client;

[Collection(nameof(KrakenarSettingsCollection))]
[Trait(Traits.Category, Categories.Unit)]
public class DependencyInjectionExtensionsTests : IDisposable
{
  private readonly EnvironmentVariableScope _environment = new();

  [Fact(DisplayName = "AddKrakenarClient: it should register settings, HTTP services and the realm service from an instance.")]
  public void Given_Settings_When_AddKrakenarClient_Then_ServicesRegistered()
  {
    KrakenarSettings settings = new() { BaseUrl = "https://krakenar.test", ApiKey = "key" };
    ServiceCollection services = new();

    IServiceCollection result = services.AddKrakenarClient(settings);

    Assert.Same(services, result);
    using ServiceProvider provider = services.BuildServiceProvider();
    Assert.Same(settings, provider.GetRequiredService<KrakenarSettings>());
    Assert.NotNull(provider.GetService<IHttpClientFactory>());
    ServiceDescriptor descriptor = Assert.Single(services, service => service.ServiceType == typeof(IRealmService));
    Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
  }

  [Fact(DisplayName = "AddKrakenarClient: it should initialize settings from configuration.")]
  public void Given_Configuration_When_AddKrakenarClient_Then_SettingsBound()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Krakenar:BaseUrl"] = "https://krakenar.test",
        ["Krakenar:Bearer"] = "token"
      })
      .Build();
    ServiceCollection services = new();

    services.AddKrakenarClient(configuration);

    using ServiceProvider provider = services.BuildServiceProvider();
    KrakenarSettings settings = provider.GetRequiredService<KrakenarSettings>();
    Assert.Equal("https://krakenar.test", settings.BaseUrl);
    Assert.Equal("token", settings.Bearer);
    Assert.Contains(services, service => service.ServiceType == typeof(IRealmService));
  }

  [Fact(DisplayName = "AddKrakenarClient: it should reject invalid configuration.")]
  public void Given_InvalidConfiguration_When_AddKrakenarClient_Then_ValidationException()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Krakenar:ApiKey"] = "key",
        ["Krakenar:Bearer"] = "token"
      })
      .Build();
    ServiceCollection services = new();

    ValidationException exception = Assert.Throws<ValidationException>(() => services.AddKrakenarClient(configuration));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "AuthenticationMethodValidator");
  }

  public void Dispose() => _environment.Dispose();
}
