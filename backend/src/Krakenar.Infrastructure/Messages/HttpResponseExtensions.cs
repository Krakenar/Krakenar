namespace Krakenar.Infrastructure.Messages;

internal static class HttpResponseExtensions
{
  public static async Task<IReadOnlyDictionary<string, string>> GetDataAsync(this HttpResponseMessage response, CancellationToken cancellationToken)
  {
    Dictionary<string, string> data = new(capacity: 8);

    data["StatusCode"] = ((int)response.StatusCode).ToString("D", CultureInfo.InvariantCulture);
    data["StatusText"] = response.StatusCode.ToString();
    data["IsSuccessStatusCode"] = response.IsSuccessStatusCode.ToString();

    if (!string.IsNullOrWhiteSpace(response.ReasonPhrase))
    {
      data["ReasonPhrase"] = response.ReasonPhrase.Trim();
    }

    data["Version"] = response.Version.ToString();

    try
    {
      string? content = await response.Content.ReadAsStringAsync(cancellationToken);
      if (!string.IsNullOrWhiteSpace(content))
      {
        data["Content"] = content.Trim();
      }
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
    }

    Dictionary<string, IEnumerable<string>> headers = new(StringComparer.OrdinalIgnoreCase);
    foreach (KeyValuePair<string, IEnumerable<string>> header in response.Headers)
    {
      headers[header.Key] = header.Value;
    }
    foreach (KeyValuePair<string, IEnumerable<string>> header in response.Content.Headers)
    {
      headers[header.Key] = header.Value;
    }
    if (headers.Count > 0)
    {
      data["Headers"] = JsonSerializer.Serialize(headers);
    }

    Dictionary<string, IEnumerable<string>> trailingHeaders = new(StringComparer.OrdinalIgnoreCase);
    foreach (KeyValuePair<string, IEnumerable<string>> trailingHeader in response.TrailingHeaders)
    {
      trailingHeaders[trailingHeader.Key] = trailingHeader.Value;
    }
    if (trailingHeaders.Count > 0)
    {
      data["TrailingHeaders"] = JsonSerializer.Serialize(trailingHeaders);
    }

    return data.AsReadOnly();
  }
}
