using FluentValidation;
using Logitar;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Infrastructure;

public sealed record HttpSettings
{
  private const string SectionKey = "Http";

  public int TimeoutSeconds { get; set; }

  public static HttpSettings Initialize(IConfiguration? configuration = null)
  {
    HttpSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    settings.TimeoutSeconds = EnvironmentHelper.GetInt32("HTTP_TIMEOUT_SECONDS", settings.TimeoutSeconds);

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  private sealed class Validator : AbstractValidator<HttpSettings>
  {
    public Validator()
    {
      RuleFor(x => x.TimeoutSeconds).InclusiveBetween(1, 120);
    }
  }
}
