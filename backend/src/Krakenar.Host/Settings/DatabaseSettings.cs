using FluentValidation;
using Krakenar.Infrastructure;
using Logitar;

namespace Krakenar.Host.Settings;

internal sealed class DatabaseSettings
{
  private const string SectionKey = "Database";

  public DatabaseProvider Provider { get; set; }
  public bool Migrate { get; set; }

  public static DatabaseSettings Initialize(IConfiguration? configuration = null)
  {
    DatabaseSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    settings.Provider = EnvironmentHelper.GetEnum("DATABASE_PROVIDER", settings.Provider);
    settings.Migrate = EnvironmentHelper.GetBoolean("DATABASE_MIGRATE", settings.Migrate);

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  private sealed class Validator : AbstractValidator<DatabaseSettings>
  {
    public Validator()
    {
      RuleFor(x => x.Provider).IsInEnum();
    }
  }
}
