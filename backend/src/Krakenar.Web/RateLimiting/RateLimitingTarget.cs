namespace Krakenar.Web.RateLimiting;

internal static class RateLimitingTarget
{
  private const string UnknownIdentity = "unknown";

  private static readonly object _key = new();

  public static string Get(HttpContext context)
  {
    if (context.Items.TryGetValue(_key, out object? value) && value is string identity && !string.IsNullOrWhiteSpace(identity))
    {
      return identity;
    }

    return UnknownIdentity;
  }

  public static void Set(HttpContext context, string identity) => context.Items[_key] = identity;
}
