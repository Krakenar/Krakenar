using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Core;
using Krakenar.Core.Settings;
using Krakenar.Core.Settings.Validators;
using Krakenar.Web.Authentication;
using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace Krakenar.Web;

public static class DependencyInjectionExtensions
{
  public static IServiceCollection AddKrakenarWeb(this IServiceCollection services, IConfiguration configuration)
  {
    AdminSettings adminSettings = AdminSettings.Initialize(configuration);
    services.AddSingleton(adminSettings);

    services.AddControllersWithViews(/*options => options.Filters.Add<Logging>()*/)
      .AddJsonOptions(options =>
      {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
      });
    services.AddCors();

    services.AddKrakenarSettings();
    services.AddKrakenarAuthentication(adminSettings);
    services.AddKrakenarAuthorization(adminSettings);
    services.AddKrakenarSession(configuration);

    return services
      .AddExceptionHandler<ExceptionHandler>()
      .AddHttpContextAccessor()
      .AddProblemDetails()
      .AddSingleton<IApplicationContext, HttpApplicationContext>();
  }

  private static IServiceCollection AddKrakenarSettings(this IServiceCollection services)
  {
    return services
      .AddSingleton(serviceProvider => CorsSettings.Initialize(serviceProvider.GetService<IConfiguration>()))
      .AddSingleton(serviceProvider => TokenSettings.Initialize(serviceProvider.GetService<IConfiguration>()))
      .AddSingleton(serviceProvider =>
      {
        UniqueNameSettings settings = new();
        serviceProvider.GetService<IConfiguration>()?.GetSection("UniqueNames").Bind(settings);

        new UniqueNameSettingsValidator().ValidateAndThrow(settings);

        return settings;
      })
      .AddSingleton(serviceProvider =>
      {
        PasswordSettings settings = new();
        serviceProvider.GetService<IConfiguration>()?.GetSection("Passwords").Bind(settings);

        new PasswordSettingsValidator().ValidateAndThrow(settings);

        return settings;
      });
  }

  private static IServiceCollection AddKrakenarAuthentication(this IServiceCollection services, AdminSettings adminSettings)
  {
    AuthenticationBuilder authenticationBuilder = services.AddAuthentication()
      .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(Schemes.ApiKey, options => { })
      .AddScheme<BearerAuthenticationOptions, BearerAuthenticationHandler>(Schemes.Bearer, options => { })
      .AddScheme<SessionAuthenticationOptions, SessionAuthenticationHandler>(Schemes.Session, options => { });
    if (adminSettings.EnableBasicAuthentication)
    {
      authenticationBuilder.AddScheme<BasicAuthenticationOptions, BasicAuthenticationHandler>(Schemes.Basic, options => { });
    }

    return services.AddTransient<IOpenAuthenticationService, OpenAuthenticationService>();
  }

  private static IServiceCollection AddKrakenarAuthorization(this IServiceCollection services, AdminSettings adminSettings)
  {
    List<string> authenticationSchemes = new(capacity: 4)
    {
      Schemes.ApiKey,
      Schemes.Bearer,
      Schemes.Session
    };
    if (adminSettings.EnableBasicAuthentication)
    {
      authenticationSchemes.Add(Schemes.Basic);
    }
    services.AddAuthorizationBuilder().SetDefaultPolicy(new AuthorizationPolicyBuilder(authenticationSchemes.ToArray()).RequireAuthenticatedUser().Build());

    return services;
  }

  private static IServiceCollection AddKrakenarSession(this IServiceCollection services, IConfiguration configuration)
  {
    CookiesSettings cookiesSettings = CookiesSettings.Initialize(configuration);
    services.AddSingleton(cookiesSettings);
    services.AddSession(options =>
    {
      options.Cookie.SameSite = cookiesSettings.Session.SameSite;
      options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    });
    services.AddDistributedMemoryCache();

    return services;
  }
}
