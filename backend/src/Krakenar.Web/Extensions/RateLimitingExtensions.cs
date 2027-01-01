using Krakenar.Web.Settings;

namespace Krakenar.Web.Extensions;

public static class RateLimitingExtensions
{
  public static void UseKrakenarRateLimiting(this WebApplication application)
  {
    RateLimitingSettings settings = application.Services.GetRequiredService<RateLimitingSettings>();
    if (settings.IsEnabled)
    {
      application.UseRateLimiter();
    }
  }
}
