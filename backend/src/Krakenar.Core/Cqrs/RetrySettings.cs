using Logitar;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Core.Cqrs;

public record RetrySettings
{
  public const string SectionKey = "Retry";

  public RetryAlgorithm Algorithm { get; set; }
  public int Delay { get; set; }
  public int ExponentialBase { get; set; }
  public int RandomVariation { get; set; }

  public int MaximumRetries { get; set; }
  public int MaximumDelay { get; set; }

  public static RetrySettings Initialize(IConfiguration configuration)
  {
    RetrySettings settings = configuration.GetSection(SectionKey).Get<RetrySettings>() ?? new();

    settings.Algorithm = EnvironmentHelper.GetEnum("RETRY_ALGORITHM", settings.Algorithm);
    settings.Delay = EnvironmentHelper.GetInt32("RETRY_DELAY", settings.Delay);
    settings.ExponentialBase = EnvironmentHelper.GetInt32("RETRY_EXPONENTIAL_BASE", settings.ExponentialBase);
    settings.RandomVariation = EnvironmentHelper.GetInt32("RETRY_RANDOM_VARIATION", settings.RandomVariation);

    settings.MaximumRetries = EnvironmentHelper.GetInt32("RETRY_MAXIMUM_RETRIES", settings.MaximumRetries);
    settings.MaximumDelay = EnvironmentHelper.GetInt32("RETRY_MAXIMUM_DELAY", settings.MaximumDelay);

    return settings;
  }

  public void Validate()
  {
    List<string> errors = new(capacity: 7);

    if (Delay < 0)
    {
      errors.Add($"'{nameof(Delay)}' must be greater than or equal to 0.");
    }
    if (MaximumDelay < 0)
    {
      errors.Add($"'{nameof(MaximumDelay)}' must be greater than or equal to 0.");
    }

    switch (Algorithm)
    {
      case RetryAlgorithm.Exponential:
        if (Delay <= 0)
        {
          errors.Add($"'{nameof(Delay)}' must be greater than 0.");
        }
        if (ExponentialBase <= 1)
        {
          errors.Add($"'{nameof(ExponentialBase)}' must be greater than 1.");
        }
        break;
      case RetryAlgorithm.Fixed:
        if (MaximumDelay > 0)
        {
          errors.Add($"'{nameof(MaximumDelay)}' must be 0 when '{nameof(Algorithm)}' is {Algorithm}.");
        }
        break;
      case RetryAlgorithm.Linear:
        if (Delay <= 0)
        {
          errors.Add($"'{nameof(Delay)}' must be greater than 0.");
        }
        break;
      case RetryAlgorithm.Random:
        if (Delay <= 0)
        {
          errors.Add($"'{nameof(Delay)}' must be greater than 0.");
        }
        if (RandomVariation <= 0)
        {
          errors.Add($"'{nameof(RandomVariation)}' must be greater than 0.");
        }
        if (RandomVariation > Delay)
        {
          errors.Add($"'{nameof(RandomVariation)}' must be less than or equal to '{nameof(Delay)}'.");
        }
        if (MaximumDelay > 0)
        {
          errors.Add($"'{nameof(MaximumDelay)}' must be 0 when '{nameof(Algorithm)}' is {Algorithm}.");
        }
        break;
      case RetryAlgorithm.None:
        break;
      default:
        errors.Add($"'{nameof(Algorithm)}' is not a valid retry algorithm.");
        break;
    }

    if (MaximumRetries < 0)
    {
      errors.Add($"'{nameof(MaximumRetries)}' must be greater than or equal to 0.");
    }

    if (errors.Count > 0)
    {
      StringBuilder message = new("Validation failed.");
      foreach (string error in errors)
      {
        message.AppendLine().Append(" - ").Append(error);
      }
      throw new InvalidOperationException(message.ToString());
    }
  }
}
