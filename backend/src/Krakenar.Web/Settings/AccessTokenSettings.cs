namespace Krakenar.Web.Settings;

internal sealed record AccessTokenSettings
{
  public string Type { get; set; } = "at+jwt";
  public int LifetimeSeconds { get; set; } = 300;
}
