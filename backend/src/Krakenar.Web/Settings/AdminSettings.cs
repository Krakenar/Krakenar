using FluentValidation;
using Logitar;

namespace Krakenar.Web.Settings;

public sealed class AdminSettings
{
  private const string SectionKey = "Admin";

  public string Title { get; set; } = "Krakenar API";
  public Version Version { get; set; } = new(3, 0, 0);
  public string BasePath { get; set; } = "admin";
  public bool EnableBasicAuthentication { get; set; }
  public bool EnableSwagger { get; set; }
  public bool ExposeErrorDetail { get; set; }

  public static AdminSettings Initialize(IConfiguration? configuration = null)
  {
    AdminSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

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

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  private sealed class Validator : AbstractValidator<AdminSettings>
  {
    public Validator()
    {
      RuleFor(x => x.Title).NotEmpty();
      RuleFor(x => x.BasePath).NotEmpty();
    }
  }
}
