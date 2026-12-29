using Krakenar.Web.Settings;

namespace Krakenar.Web.Extensions;

public static class HstsExtensions
{
  public static void UseKrakenarHsts(this WebApplication application)
  {
    HstsSettings settings = application.Services.GetRequiredService<HstsSettings>();
    if (settings.IsEnabled)
    {
      application.UseHsts();
    }
  }
}
