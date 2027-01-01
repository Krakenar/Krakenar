using Krakenar.Core.Cqrs;
using Krakenar.Core.Platform.Commands;
using Krakenar.EntityFrameworkCore;
using Krakenar.Host.Settings;
using Krakenar.OpenTelemetry;
using Microsoft.Extensions.Logging.Console;

namespace Krakenar.Host;

internal sealed class Program
{
  public static async Task Main(string[] args)
  {
    WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
    IConfiguration configuration = builder.Configuration;
    IWebHostEnvironment environment = builder.Environment;

    Startup startup = new(configuration, environment);
    startup.ConfigureServices(builder.Services);

    OpenTelemetrySettings settings = OpenTelemetrySettings.Initialize(configuration);
    if (!environment.IsDevelopment() && !string.IsNullOrWhiteSpace(settings.OtlpEndpoint))
    {
      builder.Logging.AddFilter<ConsoleLoggerProvider>(category: null, LogLevel.None);
    }

    WebApplication application = builder.Build();

    Startup.Configure(application);

    using IServiceScope scope = application.Services.CreateScope();
    CommandBus commandBus = new(scope.ServiceProvider);
    await MigrateDatabaseAsync(commandBus);
    await InitializePlatformAsync(scope, commandBus);

    application.Run();
  }

  private static async Task MigrateDatabaseAsync(CommandBus commandBus, CancellationToken cancellationToken = default)
  {
    MigrateDatabaseCommand command = new();
    await commandBus.ExecuteAsync(command, cancellationToken);
  }

  private static async Task InitializePlatformAsync(IServiceScope scope, CommandBus commandBus, CancellationToken cancellationToken = default)
  {
    IConfiguration? configuration = scope.ServiceProvider.GetService<IConfiguration>();
    DefaultSettings defaults = DefaultSettings.Initialize(configuration);
    InitializePlatformCommand command = new(defaults.DefaultLocale, defaults.Username, defaults.Password);
    await commandBus.ExecuteAsync(command, cancellationToken);
  }
}
