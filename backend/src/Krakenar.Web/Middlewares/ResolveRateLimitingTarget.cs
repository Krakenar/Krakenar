using Krakenar.Web.RateLimiting;
using System.Security.Cryptography;

namespace Krakenar.Web.Middlewares;

public sealed class ResolveRateLimitingTarget
{
  private readonly RequestDelegate _next;

  public ResolveRateLimitingTarget(RequestDelegate next)
  {
    _next = next;
  }

  public async Task InvokeAsync(HttpContext context)
  {
    string? identity = await ResolveAsync(context);
    if (!string.IsNullOrWhiteSpace(identity))
    {
      RateLimitingTarget.Set(context, identity);
    }

    await _next(context);
  }

  private static async Task<string?> ResolveAsync(HttpContext context)
  {
    if (!HttpMethods.IsPost(context.Request.Method))
    {
      return null;
    }

    PathString path = context.Request.Path;
    if (IsPasswordPath(path) || IsOneTimePasswordValidationPath(path))
    {
      return GetRouteId(context);
    }

    if (!RequiresBodyIdentity(path))
    {
      return null;
    }

    context.Request.EnableBuffering();
    if (context.Request.Body.CanSeek)
    {
      context.Request.Body.Position = 0;
    }
    using JsonDocument? document = await ReadJsonAsync(context.Request);
    if (context.Request.Body.CanSeek)
    {
      context.Request.Body.Position = 0;
    }
    if (document is null)
    {
      return null;
    }

    if (path.Equals("/api/keys/authenticate", StringComparison.OrdinalIgnoreCase))
    {
      return HashSecret(ReadString(document.RootElement, "xApiKey"));
    }

    if (path.Equals("/api/auth/token", StringComparison.OrdinalIgnoreCase))
    {
      string? username = ReadNestedString(document.RootElement, "credentials", "username");
      if (!string.IsNullOrWhiteSpace(username))
      {
        return Normalize(username);
      }

      return HashSecret(ReadString(document.RootElement, "refresh_token"));
    }

    return Normalize(ReadString(document.RootElement, "username"));
  }

  private static bool RequiresBodyIdentity(PathString path)
    => path.Equals("/api/auth/token", StringComparison.OrdinalIgnoreCase)
      || path.Equals("/api/sign/in", StringComparison.OrdinalIgnoreCase)
      || path.Equals("/api/keys/authenticate", StringComparison.OrdinalIgnoreCase)
      || path.Equals("/api/sessions/sign/in", StringComparison.OrdinalIgnoreCase)
      || path.Equals("/api/users/authenticate", StringComparison.OrdinalIgnoreCase);

  private static bool IsOneTimePasswordValidationPath(PathString path)
  {
    string? value = path.Value;
    return value is not null
      && value.StartsWith("/api/one-time-passwords/", StringComparison.OrdinalIgnoreCase)
      && value.EndsWith("/validate", StringComparison.OrdinalIgnoreCase);
  }

  private static bool IsPasswordPath(PathString path)
  {
    string? value = path.Value;
    return value is not null
      && value.StartsWith("/api/users/", StringComparison.OrdinalIgnoreCase)
      && (value.EndsWith("/password/change", StringComparison.OrdinalIgnoreCase)
        || value.EndsWith("/password/reset", StringComparison.OrdinalIgnoreCase));
  }

  private static string? GetRouteId(HttpContext context)
  {
    if (context.Request.RouteValues.TryGetValue("id", out object? value) && value is not null)
    {
      return Normalize(value.ToString());
    }

    string[] segments = context.Request.Path.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries) ?? [];
    return segments.Length >= 3 ? Normalize(segments[2]) : null;
  }

  private static async Task<JsonDocument?> ReadJsonAsync(HttpRequest request)
  {
    if (request.ContentLength is 0)
    {
      return null;
    }

    try
    {
      return await JsonDocument.ParseAsync(request.Body, cancellationToken: request.HttpContext.RequestAborted);
    }
    catch (JsonException)
    {
      return null;
    }
  }

  private static string? ReadNestedString(JsonElement element, string parentName, string childName)
  {
    if (!TryGetProperty(element, parentName, out JsonElement parent) || parent.ValueKind != JsonValueKind.Object)
    {
      return null;
    }

    return ReadString(parent, childName);
  }

  private static string? ReadString(JsonElement element, string propertyName)
  {
    if (!TryGetProperty(element, propertyName, out JsonElement property) || property.ValueKind != JsonValueKind.String)
    {
      return null;
    }

    return property.GetString();
  }

  private static bool TryGetProperty(JsonElement element, string propertyName, out JsonElement property)
  {
    foreach (JsonProperty candidate in element.EnumerateObject())
    {
      if (candidate.Name.Equals(propertyName, StringComparison.OrdinalIgnoreCase))
      {
        property = candidate.Value;
        return true;
      }
    }

    property = default;
    return false;
  }

  private static string? HashSecret(string? secret)
  {
    if (string.IsNullOrWhiteSpace(secret))
    {
      return null;
    }

    byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(secret.Trim()));
    return Convert.ToHexString(hash);
  }

  private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToLowerInvariant();
}
