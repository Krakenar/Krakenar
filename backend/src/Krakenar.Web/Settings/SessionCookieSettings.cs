namespace Krakenar.Web.Settings;

internal sealed record SessionCookieSettings
{
  public SameSiteMode SameSite { get; set; } = SameSiteMode.Strict;
}
