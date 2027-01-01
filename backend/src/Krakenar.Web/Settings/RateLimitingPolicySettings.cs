namespace Krakenar.Web.Settings;

internal sealed record RateLimitingPolicySettings
{
  public int PermitLimit { get; set; }
  public int Window { get; set; }
}
