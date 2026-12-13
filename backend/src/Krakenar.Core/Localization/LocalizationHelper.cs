using NodaTime;

namespace Krakenar.Core.Localization;

public static class LocalizationHelper
{
  private const int LOCALE_CUSTOM_UNSPECIFIED = 0x1000;

  public static bool IsValidLocale(string code)
  {
    try
    {
      return IsValidLocale(CultureInfo.GetCultureInfo(code));
    }
    catch (Exception)
    {
      return false;
    }
  }
  public static bool IsValidLocale(CultureInfo culture) => culture.LCID != LOCALE_CUSTOM_UNSPECIFIED && !string.IsNullOrWhiteSpace(culture.Name);

  public static bool IsValidTimeZone(string id)
  {
    try
    {
      DateTimeZone? dateTimeZone = DateTimeZoneProviders.Tzdb.GetZoneOrNull(id);
      return dateTimeZone is not null;
    }
    catch (Exception)
    {
      return false;
    }
  }
}
