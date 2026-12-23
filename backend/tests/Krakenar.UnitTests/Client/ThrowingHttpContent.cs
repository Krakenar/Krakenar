using System.Net;

namespace Krakenar.Client;

internal sealed class ThrowingHttpContent : HttpContent
{
  protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
    => throw new InvalidOperationException("The content stream failed.");

  protected override bool TryComputeLength(out long length)
  {
    length = 0;
    return false;
  }
}
