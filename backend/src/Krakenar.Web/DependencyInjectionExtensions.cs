using Krakenar.Contracts;
using Krakenar.Core;
using Krakenar.Infrastructure.Converters;
using Krakenar.Web.Authentication;
using Krakenar.Web.Authorization;
using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Server.Kestrel.Core;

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
        options.JsonSerializerOptions.Converters.Add(new DateTimeConverter());
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
      });

    services.AddKrakenarCors(configuration);
    services.AddKrakenarForwardedHeaders(configuration);
    services.AddKrakenarHsts(configuration);
    services.AddKrakenarRequestLimits(configuration);
    services.AddKrakenarRequestTimeouts(configuration);

    services.AddKrakenarAuthentication(configuration, adminSettings.EnableBasicAuthentication);
    services.AddKrakenarAuthorization(adminSettings.EnableBasicAuthentication);
    services.AddKrakenarSession(configuration);

    services.AddExceptionHandler<ExceptionHandler>();
    services.AddProblemDetails();

    services.AddHttpContextAccessor();
    services.AddSingleton<IApplicationContext, HttpApplicationContext>();

    return services;
  }

  private static IServiceCollection AddKrakenarAuthentication(this IServiceCollection services, IConfiguration configuration, bool enableBasicAuthentication)
  {
    AuthenticationBuilder authenticationBuilder = services.AddAuthentication()
      .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(Schemes.ApiKey, options => { })
      .AddScheme<BearerAuthenticationOptions, BearerAuthenticationHandler>(Schemes.Bearer, options => { })
      .AddScheme<SessionAuthenticationOptions, SessionAuthenticationHandler>(Schemes.Session, options => { });
    if (enableBasicAuthentication)
    {
      authenticationBuilder.AddScheme<BasicAuthenticationOptions, BasicAuthenticationHandler>(Schemes.Basic, options => { });
    }

    return services
      .AddSingleton(TokenSettings.Initialize(configuration))
      .AddTransient<IOpenAuthenticationService, OpenAuthenticationService>();
  }

  private static IServiceCollection AddKrakenarAuthorization(this IServiceCollection services, bool enableBasicAuthentication)
  {
    List<string> authenticationSchemes = new(capacity: 4)
    {
      Schemes.ApiKey,
      Schemes.Bearer,
      Schemes.Session
    };
    if (enableBasicAuthentication)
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

  private static IServiceCollection AddKrakenarCors(this IServiceCollection services, IConfiguration configuration)
  {
    services.AddSingleton(CorsSettings.Initialize(configuration));
    services.AddCors();
    return services;
  }

  private static IServiceCollection AddKrakenarForwardedHeaders(this IServiceCollection services, IConfiguration configuration)
  {
    ForwardedHeadersSettings forwardedHeadersSettings = ForwardedHeadersSettings.Initialize(configuration);
    services.AddSingleton(forwardedHeadersSettings);
    services.Configure<ForwardedHeadersOptions>(forwardedHeadersSettings.Apply);
    return services;
  }

  private static IServiceCollection AddKrakenarHsts(this IServiceCollection services, IConfiguration configuration)
  {
    HstsSettings hstsSettings = HstsSettings.Initialize(configuration);
    services.AddSingleton(hstsSettings);
    services.AddHsts(hstsSettings.Apply);
    return services;
  }

  private static IServiceCollection AddKrakenarRequestLimits(this IServiceCollection services, IConfiguration configuration)
  {
    RequestLimitSettings requestLimitsSettings = RequestLimitSettings.Initialize(configuration);
    services.AddSingleton(requestLimitsSettings);
    services.Configure<KestrelServerOptions>(requestLimitsSettings.Apply);
    services.Configure<IISServerOptions>(requestLimitsSettings.Apply);
    services.Configure<FormOptions>(requestLimitsSettings.Apply);
    services.Configure<MvcOptions>(requestLimitsSettings.Apply);
    return services;
  }

  private static IServiceCollection AddKrakenarRequestTimeouts(this IServiceCollection services, IConfiguration configuration)
  {
    RequestTimeoutSettings requestTimeoutSettings = RequestTimeoutSettings.Initialize(configuration);
    services.AddSingleton(requestTimeoutSettings);
    services.AddRequestTimeouts(requestTimeoutSettings.Apply);
    return services;
  }

  private static IServiceCollection AddKrakenarSession(this IServiceCollection services, IConfiguration configuration)
  {
    CookiesSettings cookiesSettings = CookiesSettings.Initialize(configuration);
    services.AddSingleton(cookiesSettings);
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
