using FluentValidation;
using Krakenar.Client.ApiKeys;
using Krakenar.Client.Configuration;
using Krakenar.Client.Contents;
using Krakenar.Client.Dashboard;
using Krakenar.Client.Fields;
using Krakenar.Client.Localization;
using Krakenar.Client.Messages;
using Krakenar.Client.Passwords;
using Krakenar.Client.Realms;
using Krakenar.Client.Roles;
using Krakenar.Client.Senders;
using Krakenar.Client.Sessions;
using Krakenar.Client.Templates;
using Krakenar.Client.Tokens;
using Krakenar.Client.Users;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Configuration;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Dashboard;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Passwords;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Sessions;
using Krakenar.Contracts.Templates;
using Krakenar.Contracts.Tokens;
using Krakenar.Contracts.Users;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Client;

[Collection(nameof(KrakenarSettingsCollection))]
[Trait(Traits.Category, Categories.Unit)]
public class DependencyInjectionExtensionsTests : IDisposable
{
  private readonly EnvironmentVariableScope _environment = new();

  [Fact(DisplayName = "AddKrakenarClient: it should register settings, HTTP services and every client from an instance.")]
  public void Given_Settings_When_AddKrakenarClient_Then_ServicesRegistered()
  {
    KrakenarSettings settings = new() { BaseUrl = "https://krakenar.test", ApiKey = "key" };
    ServiceCollection services = new();

    IServiceCollection result = services.AddKrakenarClient(settings);

    Assert.Same(services, result);
    using ServiceProvider provider = services.BuildServiceProvider();
    Assert.Same(settings, provider.GetRequiredService<KrakenarSettings>());
    Assert.NotNull(provider.GetService<IHttpClientFactory>());
    AssertRegisteredClients(services, provider);
  }

  [Fact(DisplayName = "AddKrakenarClient: it should initialize settings from configuration and register every client.")]
  public void Given_Configuration_When_AddKrakenarClient_Then_SettingsBound()
  {
    IConfiguration configuration = BuildConfiguration(new Dictionary<string, string?>
    {
      ["Krakenar:BaseUrl"] = "https://krakenar.test",
      ["Krakenar:Bearer"] = "token"
    });
    ServiceCollection services = new();

    IServiceCollection result = services.AddKrakenarClient(configuration);

    Assert.Same(services, result);
    using ServiceProvider provider = services.BuildServiceProvider();
    KrakenarSettings settings = provider.GetRequiredService<KrakenarSettings>();
    Assert.Equal("https://krakenar.test", settings.BaseUrl);
    Assert.Equal("token", settings.Bearer);
    AssertRegisteredClients(services, provider);
  }

  [Fact(DisplayName = "AddKrakenarClient: it should resolve each service as a singleton client.")]
  public void Given_RegisteredServices_When_ResolvedTwice_Then_SameInstances()
  {
    ServiceCollection services = new();
    services.AddKrakenarClient(new KrakenarSettings { BaseUrl = "https://krakenar.test" });
    using ServiceProvider provider = services.BuildServiceProvider();

    Assert.Same(provider.GetRequiredService<IRealmService>(), provider.GetRequiredService<IRealmService>());
    Assert.Same(provider.GetRequiredService<IUserService>(), provider.GetRequiredService<IUserService>());
    Assert.IsType<RealmClient>(provider.GetRequiredService<IRealmService>());
    Assert.IsType<UserClient>(provider.GetRequiredService<IUserService>());
  }

  [Fact(DisplayName = "AddKrakenarClient: it should reject invalid configuration.")]
  public void Given_InvalidConfiguration_When_AddKrakenarClient_Then_ValidationException()
  {
    IConfiguration configuration = BuildConfiguration(new Dictionary<string, string?>
    {
      ["Krakenar:ApiKey"] = "key",
      ["Krakenar:Bearer"] = "token"
    });
    ServiceCollection services = new();

    ValidationException exception = Assert.Throws<ValidationException>(() => services.AddKrakenarClient(configuration));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "AuthenticationMethodValidator");
  }

  [Fact(DisplayName = "AddKrakenarClient: it should reject blank basic credentials from configuration.")]
  public void Given_BlankBasicCredentials_When_AddKrakenarClient_Then_ValidationException()
  {
    IConfiguration configuration = BuildConfiguration(new Dictionary<string, string?>
    {
      ["Krakenar:Basic:Username"] = " ",
      ["Krakenar:Basic:Password"] = "secret"
    });
    ServiceCollection services = new();

    ValidationException exception = Assert.Throws<ValidationException>(() => services.AddKrakenarClient(configuration));

    Assert.Contains(exception.Errors, error => error.PropertyName.Contains("Username") && error.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "AddKrakenarClient: it should register every client when configuration has no Krakenar section.")]
  public void Given_EmptyConfiguration_When_AddKrakenarClient_Then_ServicesRegistered()
  {
    IConfiguration configuration = BuildConfiguration([]);
    ServiceCollection services = new();

    services.AddKrakenarClient(configuration);

    using ServiceProvider provider = services.BuildServiceProvider();
    KrakenarSettings settings = provider.GetRequiredService<KrakenarSettings>();
    Assert.Null(settings.BaseUrl);
    Assert.Null(settings.ApiKey);
    Assert.Null(settings.Bearer);
    AssertRegisteredClients(services, provider);
  }

  [Fact(DisplayName = "AddKrakenarClient: it should reject invalid settings when a client is resolved.")]
  public void Given_InvalidSettingsInstance_When_ResolvingClient_Then_ValidationException()
  {
    ServiceCollection services = new();
    services.AddKrakenarClient(new KrakenarSettings { BaseUrl = "/api" });
    using ServiceProvider provider = services.BuildServiceProvider();

    ValidationException exception = Assert.Throws<ValidationException>(() => provider.GetRequiredService<IRealmService>());

    Assert.Contains(exception.Errors, error => error.PropertyName == "BaseUrl" && error.ErrorCode == "UrlValidator");
  }

  [Fact(DisplayName = "AddKrakenarClient: it should register every client when settings have no authentication.")]
  public void Given_SettingsWithoutAuthentication_When_AddKrakenarClient_Then_ServicesRegistered()
  {
    KrakenarSettings settings = new() { BaseUrl = "https://krakenar.test" };
    ServiceCollection services = new();

    services.AddKrakenarClient(settings);

    using ServiceProvider provider = services.BuildServiceProvider();
    Assert.Same(settings, provider.GetRequiredService<KrakenarSettings>());
    Assert.Null(provider.GetRequiredService<KrakenarSettings>().ApiKey);
    AssertRegisteredClients(services, provider);
  }

  public void Dispose()
  {
    _environment.Dispose();
    GC.SuppressFinalize(this);
  }

  private static IConfiguration BuildConfiguration(Dictionary<string, string?> values)
    => new ConfigurationBuilder().AddInMemoryCollection(values).Build();

  private static void AssertRegisteredClients(IServiceCollection services, IServiceProvider provider)
  {
    AssertSingleton<IApiKeyService, ApiKeyClient>(services, provider);
    AssertSingleton<IContentService, ContentClient>(services, provider);
    AssertSingleton<IContentTypeService, ContentTypeClient>(services, provider);
    AssertSingleton<IPublishedContentService, PublishedContentClient>(services, provider);
    AssertSingleton<IConfigurationService, ConfigurationClient>(services, provider);
    AssertSingleton<IDashboardService, DashboardClient>(services, provider);
    AssertSingleton<IFieldDefinitionService, FieldDefinitionClient>(services, provider);
    AssertSingleton<IFieldTypeService, FieldTypeClient>(services, provider);
    AssertSingleton<ILanguageService, LanguageClient>(services, provider);
    AssertSingleton<IMessageService, MessageClient>(services, provider);
    AssertSingleton<IOneTimePasswordService, OneTimePasswordClient>(services, provider);
    AssertSingleton<IRealmService, RealmClient>(services, provider);
    AssertSingleton<IRoleService, RoleClient>(services, provider);
    AssertSingleton<ISenderService, SenderClient>(services, provider);
    AssertSingleton<ISessionService, SessionClient>(services, provider);
    AssertSingleton<ITemplateService, TemplateClient>(services, provider);
    AssertSingleton<ITokenService, TokenClient>(services, provider);
    AssertSingleton<IUserService, UserClient>(services, provider);
  }

  private static void AssertSingleton<TService, TImplementation>(IServiceCollection services, IServiceProvider provider)
    where TService : class
    where TImplementation : class, TService
  {
    ServiceDescriptor descriptor = Assert.Single(services, service => service.ServiceType == typeof(TService));
    Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    Assert.Equal(typeof(TImplementation), descriptor.ImplementationType);
    Assert.IsType<TImplementation>(provider.GetRequiredService<TService>());
  }
}
