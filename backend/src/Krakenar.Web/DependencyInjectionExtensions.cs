using Krakenar.Contracts;
using Krakenar.Core;
using Krakenar.Core.Settings;
using Krakenar.Core.Settings.Validators;
using Krakenar.Infrastructure;
using Krakenar.Web.Authentication;
using Krakenar.Web.Settings;
using Logitar;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Krakenar.Web;

public static class DependencyInjectionExtensions
{
  public static IServiceCollection AddKrakenarWeb(this IServiceCollection services, IConfiguration configuration)
  {
    services.AddControllersWithViews(/*options => options.Filters.Add<Logging>()*/)
      .AddJsonOptions(options =>
      {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
      });
    services.AddCors();

    services.AddKrakenarSettings();
    services.AddKrakenarAuthentication();
    services.AddKrakenarAuthorization();
    services.AddKrakenarSession();

    return services
      .AddExceptionHandler<ExceptionHandler>()
      .AddHttpContextAccessor()
      .AddProblemDetails()
      .AddSingleton<IApplicationContext, HttpApplicationContext>();
  }

  private static IServiceCollection AddKrakenarSettings(this IServiceCollection services)
  {
    services.AddOptions<AdminSettings>()
      .BindConfiguration(AdminSettings.SectionKey)
      .PostConfigure(settings =>
      {
        settings.Title = EnvironmentHelper.GetString("ADMIN_TITLE", settings.Title);

        string? versionValue = EnvironmentHelper.TryGetString("ADMIN_VERSION");
        if (Version.TryParse(versionValue, out Version? version))
        {
          settings.Version = version;
        }

        settings.BasePath = EnvironmentHelper.GetString("ADMIN_BASE_PATH", settings.BasePath);
        settings.EnableBasicAuthentication = EnvironmentHelper.GetBoolean("ADMIN_ENABLE_BASIC_AUTHENTICATION", settings.EnableBasicAuthentication);
        settings.EnableSwagger = EnvironmentHelper.GetBoolean("ADMIN_ENABLE_SWAGGER", settings.EnableSwagger);
        settings.ExposeErrorDetail = EnvironmentHelper.GetBoolean("ADMIN_EXPOSE_ERROR_DETAIL", settings.ExposeErrorDetail);
      })
      .ValidateWith(new AdminSettings.Validator())
      .ValidateOnStart();

    services.AddOptions<CorsSettings>()
      .BindConfiguration(CorsSettings.SectionKey)
      .ValidateWith(new CorsSettings.Validator())
      .ValidateOnStart();

    services.AddOptions<TokenSettings>()
      .BindConfiguration(TokenSettings.SectionKey)
      .PostConfigure(settings =>
      {
        settings.SigningKey = EnvironmentHelper.GetString("TOKENS_SIGNING_KEY", settings.SigningKey);
        settings.AccessToken.Type = EnvironmentHelper.GetString("TOKENS_ACCESS_TYPE", settings.AccessToken.Type);
        settings.AccessToken.LifetimeSeconds = EnvironmentHelper.GetInt32("TOKENS_ACCESS_LIFETIME_SECONDS", settings.AccessToken.LifetimeSeconds);
      })
      .ValidateWith(new TokenSettings.Validator())
      .ValidateOnStart();

    services.AddOptions<CookiesSettings>()
      .BindConfiguration(CookiesSettings.SectionKey)
      .ValidateWith(new CookiesSettings.Validator())
      .ValidateOnStart();

    services.AddOptions<UniqueNameSettings>()
      .BindConfiguration(UniqueNameSettings.SectionKey)
      .ValidateWith(new UniqueNameSettingsValidator())
      .ValidateOnStart();

    services.AddOptions<PasswordSettings>()
      .BindConfiguration(PasswordSettings.SectionKey)
      .ValidateWith(new PasswordSettingsValidator())
      .ValidateOnStart();

    return services;
  }

  private static IServiceCollection AddKrakenarAuthentication(this IServiceCollection services)
  {
    services.AddAuthentication()
      .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(Schemes.ApiKey, options => { })
      .AddScheme<BearerAuthenticationOptions, BearerAuthenticationHandler>(Schemes.Bearer, options => { })
      .AddScheme<SessionAuthenticationOptions, SessionAuthenticationHandler>(Schemes.Session, options => { });

    services.AddOptions<AuthenticationOptions>()
      .Configure<IOptions<AdminSettings>>((options, settings) =>
      {
        if (settings.Value.EnableBasicAuthentication)
        {
          options.AddScheme(Schemes.Basic, scheme => scheme.HandlerType = typeof(BasicAuthenticationHandler));
        }
      });
    services.AddTransient<BasicAuthenticationHandler>();
    services.AddOptions<BasicAuthenticationOptions>(Schemes.Basic);

    services.AddTransient<IOpenAuthenticationService, OpenAuthenticationService>();

    return services;
  }

  private static IServiceCollection AddKrakenarAuthorization(this IServiceCollection services)
  {
    services.AddAuthorizationBuilder();

    services.AddOptions<AuthorizationOptions>()
      .Configure<IOptions<AdminSettings>>((options, settings) =>
      {
        List<string> authenticationSchemes = new(capacity: 4) { Schemes.ApiKey, Schemes.Bearer, Schemes.Session };
        if (settings.Value.EnableBasicAuthentication)
        {
          authenticationSchemes.Add(Schemes.Basic);
        }
        options.DefaultPolicy = new AuthorizationPolicyBuilder(authenticationSchemes.ToArray()).RequireAuthenticatedUser().Build();
      });

    return services;
  }

  private static IServiceCollection AddKrakenarSession(this IServiceCollection services)
  {
    services.AddOptions<SessionOptions>()
      .Configure<IOptions<CookiesSettings>>((options, settings) =>
      {
        options.Cookie.SameSite = settings.Value.Session.SameSite;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
      });
    services.AddDistributedMemoryCache();

    return services;
  }
}
