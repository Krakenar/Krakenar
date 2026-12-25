using System.Net.Sockets;
using System.Text;

namespace Krakenar;

internal sealed record RawHttpResponse(int StatusCode, string Body);

internal static class RawHttp
{
  public static async Task<RawHttpResponse> GetAsync(Uri baseAddress, string path, IEnumerable<KeyValuePair<string, string>> headers, CancellationToken cancellationToken = default)
  {
    StringBuilder request = new();
    request.Append("GET ").Append(path).Append(" HTTP/1.1\r\n");
    request.Append("Host: ").Append(baseAddress.Authority).Append("\r\n");
    foreach (KeyValuePair<string, string> header in headers)
    {
      request.Append(header.Key).Append(": ").Append(header.Value).Append("\r\n");
    }
    request.Append("Connection: close\r\n\r\n");

    using TcpClient client = new();
    await client.ConnectAsync(baseAddress.Host, baseAddress.Port, cancellationToken);
    await using NetworkStream stream = client.GetStream();

    byte[] requestBytes = Encoding.ASCII.GetBytes(request.ToString());
    await stream.WriteAsync(requestBytes, cancellationToken);

    using MemoryStream buffer = new();
    await stream.CopyToAsync(buffer, cancellationToken);
    return Parse(Encoding.UTF8.GetString(buffer.ToArray()));
  }

  private static RawHttpResponse Parse(string response)
  {
    int separator = response.IndexOf("\r\n\r\n", StringComparison.Ordinal);
    if (separator < 0)
    {
      throw new InvalidOperationException("The raw HTTP response is missing the header separator.");
    }

    string headerText = response[..separator];
    string body = response[(separator + 4)..];
    string[] headerLines = headerText.Split("\r\n");
    string[] statusParts = headerLines[0].Split(' ', 3);
    if (statusParts.Length < 2 || !int.TryParse(statusParts[1], out int statusCode))
    {
      throw new InvalidOperationException($"The raw HTTP status line is not valid: '{headerLines[0]}'.");
    }

    bool chunked = headerLines.Any(line => line.StartsWith("Transfer-Encoding:", StringComparison.OrdinalIgnoreCase)
      && line.Contains("chunked", StringComparison.OrdinalIgnoreCase));
    if (chunked)
    {
      body = DecodeChunked(body);
    }

    return new RawHttpResponse(statusCode, body);
  }

  private static string DecodeChunked(string body)
  {
    StringBuilder decoded = new();
    int index = 0;
    while (index < body.Length)
    {
      int lineEnd = body.IndexOf("\r\n", index, StringComparison.Ordinal);
      if (lineEnd < 0)
      {
        break;
      }

      string sizeText = body[index..lineEnd];
      int extension = sizeText.IndexOf(';');
      if (extension >= 0)
      {
        sizeText = sizeText[..extension];
      }
      int size = Convert.ToInt32(sizeText.Trim(), 16);
      index = lineEnd + 2;
      if (size == 0)
      {
        break;
      }

      decoded.Append(body, index, size);
      index += size + 2;
    }
    return decoded.ToString();
  }
}
