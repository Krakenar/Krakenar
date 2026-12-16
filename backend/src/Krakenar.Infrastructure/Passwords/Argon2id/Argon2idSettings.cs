using FluentValidation;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Infrastructure.Passwords.Argon2id;

public sealed record Argon2idSettings
{
  private const string SectionKey = "Passwords:Argon2id";

  public int MemorySize { get; set; } = 65536;
  public int Iterations { get; set; } = 3;
  public int DegreeOfParallelism { get; set; } = 4;
  public int SaltLength { get; set; } = 32;
  public int? HashLength { get; set; }

  public static Argon2idSettings Initialize(IConfiguration? configuration = null)
  {
    Argon2idSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  private sealed class Validator : AbstractValidator<Argon2idSettings>
  {
    public Validator()
    {
      RuleFor(x => x.DegreeOfParallelism).InclusiveBetween(Argon2idConstants.MinimumDegreeOfParallelism, Argon2idConstants.MaximumDegreeOfParallelism);
      RuleFor(x => x.MemorySize).Cascade(CascadeMode.Stop)
        .InclusiveBetween(Argon2idConstants.MinimumMemorySize, Argon2idConstants.MaximumMemorySize)
        .Must((settings, memorySize) => memorySize >= (long)Argon2idConstants.MinimumMemorySize * settings.DegreeOfParallelism)
        .WithErrorCode("MemorySizeValidator")
        .WithMessage($"The memory size must be at least {Argon2idConstants.MinimumMemorySize} KiB per degree of parallelism.");
      RuleFor(x => x.Iterations).InclusiveBetween(Argon2idConstants.MinimumIterations, Argon2idConstants.MaximumIterations);
      RuleFor(x => x.SaltLength).InclusiveBetween(Argon2idConstants.MinimumSaltLength, Argon2idConstants.MaximumSaltLength);
      RuleFor(x => x.HashLength).InclusiveBetween(Argon2idConstants.MinimumHashLength, Argon2idConstants.MaximumHashLength);
    }
  }
}
