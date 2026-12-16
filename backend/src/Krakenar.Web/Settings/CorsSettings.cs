using FluentValidation;

namespace Krakenar.Web.Settings;

internal sealed record CorsSettings
{
  private const string SectionKey = "Cors";

  public bool AllowAnyOrigin { get; set; }
  public string[] AllowedOrigins { get; set; } = [];

  public bool AllowAnyMethod { get; set; }
  public string[] AllowedMethods { get; set; } = [];

  public bool AllowAnyHeader { get; set; }
  public string[] AllowedHeaders { get; set; } = [];

  public bool AllowCredentials { get; set; }

  public static CorsSettings Initialize(IConfiguration? configuration = null)
  {
    CorsSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    new Validator().ValidateAndThrow(settings);

    return settings;
  }

  private sealed class Validator : AbstractValidator<CorsSettings>
  {
    public Validator()
    {
      RuleFor(x => x).Must(HaveValidOrigins)
        .WithErrorCode("OriginsValidator")
        .WithMessage("Allowed origins must not be specified when any origin is allowed.");
      RuleFor(x => x).Must(HaveValidMethods)
        .WithErrorCode("MethodsValidator")
        .WithMessage("Allowed methods must not be specified when any method is allowed.");
      RuleFor(x => x).Must(HaveValidHeaders)
        .WithErrorCode("HeadersValidator")
        .WithMessage("Allowed headers must not be specified when any header is allowed.");
      RuleFor(x => x).Must(x => !x.AllowAnyOrigin || !x.AllowCredentials)
        .WithErrorCode("CredentialsValidator")
        .WithMessage("Credentials cannot be allowed when any origin is allowed.");
    }

    private static bool HaveValidOrigins(CorsSettings cors) => !cors.AllowAnyOrigin || cors.AllowedOrigins.Length == 0;
    private static bool HaveValidMethods(CorsSettings cors) => !cors.AllowAnyMethod || cors.AllowedMethods.Length == 0;
    private static bool HaveValidHeaders(CorsSettings cors) => !cors.AllowAnyHeader || cors.AllowedHeaders.Length == 0;
  }
}
