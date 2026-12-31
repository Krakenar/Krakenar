using FluentValidation;
using Logitar;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Infrastructure.Messages;

public sealed class SmtpSettings
{
  private const string SectionKey = "Smtp";

  public int TimeoutSeconds { get; set; }

  public static SmtpSettings Initialize(IConfiguration? configuration = null)
  {
    SmtpSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    settings.TimeoutSeconds = EnvironmentHelper.GetInt32("SMTP_TIMEOUT_SECONDS", settings.TimeoutSeconds);

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  private sealed class Validator : AbstractValidator<SmtpSettings>
  {
    public Validator()
    {
      RuleFor(x => x.TimeoutSeconds).InclusiveBetween(1, 120);
    }
  }
}
