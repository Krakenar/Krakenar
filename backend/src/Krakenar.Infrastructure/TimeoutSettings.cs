using FluentValidation;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Infrastructure;

public sealed record TimeoutSettings
{
  public const int DefaultHttpSeconds = 15;
  public const int DefaultSmtpSeconds = 30;
  public const int DefaultDatabaseCommandSeconds = 30;
  public const int DefaultDatabaseConnectionSeconds = 15;
  public const int MaximumSeconds = 120;

  private const string SectionKey = "Timeouts";

  public int HttpSeconds { get; set; } = DefaultHttpSeconds;
  public int SmtpSeconds { get; set; } = DefaultSmtpSeconds;
  public int DatabaseCommandSeconds { get; set; } = DefaultDatabaseCommandSeconds;
  public int DatabaseConnectionSeconds { get; set; } = DefaultDatabaseConnectionSeconds;

  public TimeSpan Http => TimeSpan.FromSeconds(HttpSeconds);
  public TimeSpan Smtp => TimeSpan.FromSeconds(SmtpSeconds);

  public static TimeoutSettings Initialize(IConfiguration? configuration = null)
  {
    TimeoutSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  private sealed class Validator : AbstractValidator<TimeoutSettings>
  {
    public Validator()
    {
      RuleFor(x => x.HttpSeconds).InclusiveBetween(1, MaximumSeconds);
      RuleFor(x => x.SmtpSeconds).InclusiveBetween(1, MaximumSeconds);
      RuleFor(x => x.DatabaseCommandSeconds).InclusiveBetween(1, MaximumSeconds);
      RuleFor(x => x.DatabaseConnectionSeconds).InclusiveBetween(1, MaximumSeconds);
    }
  }
}
