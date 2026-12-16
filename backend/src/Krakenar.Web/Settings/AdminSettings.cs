using FluentValidation;

namespace Krakenar.Web.Settings;

public sealed class AdminSettings
{
  public const string SectionKey = "Admin";

  public string Title { get; set; } = "Krakenar API";
  public Version Version { get; set; } = new(3, 0, 0);
  public string BasePath { get; set; } = "admin";
  public bool EnableBasicAuthentication { get; set; }
  public bool EnableSwagger { get; set; }
  public bool ExposeErrorDetail { get; set; }

  public sealed class Validator : AbstractValidator<AdminSettings>
  {
    public Validator()
    {
      RuleFor(x => x.Title).NotEmpty();
      RuleFor(x => x.BasePath).NotEmpty();
    }
  }
}
