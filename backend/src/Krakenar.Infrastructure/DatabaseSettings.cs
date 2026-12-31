using FluentValidation;
using Logitar;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Infrastructure;

public sealed class DatabaseSettings
{
  private const string SectionKey = "Database";
  private const int MaximumTimeoutSeconds = 120;

  public DatabaseProvider Provider { get; set; }
  public bool Migrate { get; set; }

  public int CommandTimeoutSeconds { get; set; }
  public int ConnectionTimeoutSeconds { get; set; }

  public static DatabaseSettings Initialize(IConfiguration? configuration = null)
  {
    DatabaseSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    settings.Provider = EnvironmentHelper.GetEnum("DATABASE_PROVIDER", settings.Provider);
    settings.Migrate = EnvironmentHelper.GetBoolean("DATABASE_MIGRATE", settings.Migrate);
    settings.CommandTimeoutSeconds = EnvironmentHelper.GetInt32("DATABASE_COMMAND_TIMEOUT_SECONDS", settings.CommandTimeoutSeconds);
    settings.ConnectionTimeoutSeconds = EnvironmentHelper.GetInt32("DATABASE_CONNECTION_TIMEOUT_SECONDS", settings.ConnectionTimeoutSeconds);

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  private sealed class Validator : AbstractValidator<DatabaseSettings>
  {
    public Validator()
    {
      RuleFor(x => x.Provider).IsInEnum();

      RuleFor(x => x.CommandTimeoutSeconds).InclusiveBetween(1, MaximumTimeoutSeconds);
      RuleFor(x => x.ConnectionTimeoutSeconds).InclusiveBetween(1, MaximumTimeoutSeconds);
    }
  }
}
