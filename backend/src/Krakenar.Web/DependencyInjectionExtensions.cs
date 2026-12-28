using Krakenar.Contracts;
using Krakenar.Core;
using Krakenar.Web.Authentication;
using Krakenar.Web.Authorization;
using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;

namespace Krakenar.Web;

public static class DependencyInjectionExtensions
{
  public static IServiceCollection AddKrakenarWeb(this IServiceCollection services, IConfiguration configuration)
  {
    AdminSettings adminSettings = AdminSettings.Initialize(configuration);
    services.AddSingleton(adminSettings);

    services.AddControllersWithViews()
      .AddJsonOptions(options =>
      {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
      });
    services.AddCors();

    CookiesSettings cookiesSettings = CookiesSettings.Initialize(configuration);
    CorsSettings corsSettings = CorsSettings.Initialize(configuration);
    ForwardedHeadersSettings forwardedHeadersSettings = ForwardedHeadersSettings.Initialize(configuration);
    HstsSettings hstsSettings = HstsSettings.Initialize(configuration);
    TokenSettings tokenSettings = TokenSettings.Initialize(configuration);
    services.AddSingleton(cookiesSettings);
    services.AddSingleton(corsSettings);
    services.AddSingleton(forwardedHeadersSettings);
    services.AddSingleton(hstsSettings);
    services.AddSingleton(tokenSettings);

    services.Configure<ForwardedHeadersOptions>(forwardedHeadersSettings.Apply);
    services.AddHsts(hstsSettings.Apply);
    services.AddKrakenarAuthentication(adminSettings);
    services.AddKrakenarAuthorization(adminSettings);
    services.AddKrakenarSession(cookiesSettings);

    return services
      .AddExceptionHandler<ExceptionHandler>()
      .AddHttpContextAccessor()
      .AddProblemDetails()
      .AddSingleton<IApplicationContext, HttpApplicationContext>();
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
    AuthorizationPolicy policy = new AuthorizationPolicyBuilder(authenticationSchemes.ToArray())
      .RequireAuthenticatedUser()
      .RequireAssertion(GlobalPrincipalRequirement.IsSatisfied)
      .Build();
    services.AddAuthorizationBuilder()
      .SetDefaultPolicy(policy)
      .SetFallbackPolicy(policy);

    return services;
  }

  private static IServiceCollection AddKrakenarSession(this IServiceCollection services, CookiesSettings cookiesSettings)
  {
    services.AddSession(options =>
    {
      options.Cookie.HttpOnly = true;
      options.Cookie.SameSite = cookiesSettings.Session.SameSite;
      options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    });
    services.AddDistributedMemoryCache();

    return services;
  }
}
