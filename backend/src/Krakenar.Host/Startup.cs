using Krakenar.Core;
using Krakenar.EntityFrameworkCore;
using Krakenar.EntityFrameworkCore.PostgreSQL;
using Krakenar.Host.OpenApi;
using Krakenar.Host.Settings;
using Krakenar.Infrastructure;
using Krakenar.OpenTelemetry;
using Krakenar.Web;
using Krakenar.Web.Extensions;
using Krakenar.Web.Middlewares;
using Krakenar.Web.Settings;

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
    services.AddSingleton(databaseSettings);
    services.AddKrakenarEntityFrameworkCore();
    switch (databaseSettings.Provider)
    {
      case DatabaseProvider.EntityFrameworkCorePostgreSQL:
        services.AddKrakenarEntityFrameworkCorePostgreSQL(_configuration);
        healthChecks.AddDbContextCheck<KrakenarContext>();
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
  public void Configure(WebApplication application)
  {
    application.UseForwardedHeaders();
    application.UseKrakenarHsts();
    application.UseExceptionHandler();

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
    application.UseAuthorization();
    application.UseMiddleware<ResolveRealm>();
    application.UseMiddleware<ResolveSubject>();

    application.MapControllers();
    application.MapControllerRoute(name: "Admin", pattern: $"{adminSettings.BasePath}/{{**anything}}", defaults: new { Controller = "Admin", Action = "Index" });
    application.MapHealthChecks("/health").AllowAnonymous().DisableHttpMetrics();
  }
}
