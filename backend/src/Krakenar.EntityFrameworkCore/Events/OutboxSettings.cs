using FluentValidation;
using Krakenar.Infrastructure.Events;
using Microsoft.Extensions.Configuration;

namespace Krakenar.EntityFrameworkCore.Events;

internal sealed record OutboxSettings
{
  private const string SectionKey = "Outbox";

  public TimeSpan? TimeToLive { get; set; }
  public RetrySettings Retry { get; set; } = new();

  public static OutboxSettings Initialize(IConfiguration? configuration = null)
  {
    OutboxSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  private sealed class Validator : AbstractValidator<OutboxSettings>
  {
    public Validator()
    {
      RuleFor(x => x.Retry).SetValidator(new RetrySettings.Validator());
    }
  }
}
