using Microsoft.AspNetCore.Diagnostics;

namespace Krakenar.Web;

internal sealed class ExceptionHandler : IExceptionHandler
{
  public ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
  {
    throw new NotImplementedException(); // TODO(fpion): implement
  }
}
