using Krakenar.Core;
using Krakenar.EntityFrameworkCore;
using Krakenar.EntityFrameworkCore.PostgreSQL;
using Krakenar.Host.OpenApi;
using Krakenar.Infrastructure;
using Krakenar.OpenTelemetry;
using Krakenar.Web;
using Krakenar.Web.Extensions;
using Krakenar.Web.Middlewares;
using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Krakenar.Host;

internal sealed class Startup : StartupBase
{
  private readonly IConfiguration _configuration;
  private readonly IHostEnvironment _environment;

  public Startup(IConfiguration configuration, IHostEnvironment environment)
  {
    _configuration = configuration;
    _environment = environment;
  }

  public override void ConfigureServices(IServiceCollection services)
  {
    base.ConfigureServices(services);

    services.AddKrakenarCore();
    services.AddKrakenarInfrastructure();
    services.AddKrakenarWeb(_configuration);

    AdminSettings adminSettings = AdminSettings.Initialize(_configuration);
    if (adminSettings.EnableSwagger)
    {
      services.AddKrakenarSwagger(adminSettings);
    }

    services.AddKrakenarOpenTelemetry(_configuration, _environment);

    IHealthChecksBuilder healthChecks = services.AddHealthChecks();
    DatabaseSettings databaseSettings = DatabaseSettings.Initialize(_configuration);
    services.AddKrakenarEntityFrameworkCore();
    switch (databaseSettings.Provider)
    {
      case DatabaseProvider.EntityFrameworkCorePostgreSQL:
        services.AddKrakenarEntityFrameworkCorePostgreSQL(_configuration);
        healthChecks.AddCheck<PostgresReadyHealthCheck>(name: "postgresql", tags: ["ready"]);
        break;
      default:
        throw new DatabaseProviderNotSupportedException(databaseSettings.Provider);
    }
  }

  public override void Configure(IApplicationBuilder builder)
  {
    if (builder is WebApplication application)
    {
      Configure(application);
    }
  }
  public static void Configure(WebApplication application)
  {
    application.UseForwardedHeaders();
    application.UseKrakenarHsts();
    application.UseExceptionHandler();
    application.UseRequestTimeouts();

    AdminSettings adminSettings = application.Services.GetRequiredService<AdminSettings>();
    if (adminSettings.EnableSwagger)
    {
      application.UseKrakenarSwagger(adminSettings);
    }

    application.UseHttpsRedirection();
    application.UseKrakenarCors();
    application.UseStaticFiles();
    application.UseSession();
    application.UseMiddleware<RenewSession>();
    application.UseMiddleware<RedirectNotFound>();
    application.UseMiddleware<RestoreUnmatchedNotFound>();
    application.UseAuthentication();
    application.UseMiddleware<ResolveRealm>();
    application.UseMiddleware<ResolveSubject>();
    application.UseKrakenarRateLimiting();
    application.UseAuthorization();

    application.MapControllers();
    application.MapControllerRoute(name: "Admin", pattern: $"{adminSettings.BasePath}/{{**anything}}", defaults: new { Controller = "Admin", Action = "Index" });
    MapHealth(application);
  }

  private static void MapHealth(WebApplication application)
  {
    application.MapHealthChecks("/health/live", new HealthCheckOptions
    {
      Predicate = static _ => false
    }).AllowAnonymous().DisableHttpMetrics().DisableRequestTimeout().DisableRateLimiting();

    application.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
      Predicate = IsReadyCheck
    }).AllowAnonymous().DisableHttpMetrics().DisableRequestTimeout().DisableRateLimiting();

    application.MapHealthChecks("/health", new HealthCheckOptions
    {
      Predicate = IsReadyCheck
    }).AllowAnonymous().DisableHttpMetrics().DisableRequestTimeout().DisableRateLimiting();
  }
  private static bool IsReadyCheck(HealthCheckRegistration check) => check.Tags.Contains("ready");
}
